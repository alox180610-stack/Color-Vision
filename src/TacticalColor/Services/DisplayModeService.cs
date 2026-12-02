using System;
using System.Collections.Generic;
using TacticalColor.Native;

namespace TacticalColor.Services
{
    /// <summary>Un mode d'affichage : définition, fréquence, profondeur de couleur.</summary>
    public readonly struct DisplayMode : IEquatable<DisplayMode>
    {
        public DisplayMode(int width, int height, int hz, int bpp, bool interlaced)
        {
            Width = width; Height = height; Hz = hz; Bpp = bpp; Interlaced = interlaced;
        }

        public int Width { get; }
        public int Height { get; }
        public int Hz { get; }
        public int Bpp { get; }
        public bool Interlaced { get; }

        public long Pixels => (long)Width * Height;
        public bool IsValid => Width > 0 && Height > 0;

        public bool Equals(DisplayMode o) => Width == o.Width && Height == o.Height && Hz == o.Hz;
        public override bool Equals(object? o) => o is DisplayMode m && Equals(m);
        public override int GetHashCode() => (Width * 397 ^ Height) * 397 ^ Hz;
        public override string ToString() => $"{Width}×{Height} · {Hz} Hz";
    }

    /// <summary>
    /// Lecture et changement de la résolution d'un écran, via ChangeDisplaySettingsEx.
    /// API Windows documentée : aucun pilote, aucun accès matériel direct.
    /// </summary>
    public static class DisplayModeService
    {
        /// <summary>Mode actuellement affiché par cet écran, ou null si la lecture échoue.</summary>
        public static DisplayMode? Current(string deviceName)
        {
            var dm = NewDevMode();
            if (!NativeMethods.EnumDisplaySettings(deviceName, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm))
                return null;
            return FromDevMode(dm);
        }

        /// <summary>
        /// Tous les modes que le pilote déclare pour cet écran. Les modes en 8 ou 16 bits et
        /// les doublons sont écartés : ils n'apportent rien et encombrent la liste.
        /// </summary>
        public static List<DisplayMode> Enumerate(string deviceName)
        {
            var seen = new HashSet<(int, int, int)>();
            var list = new List<DisplayMode>();

            for (int i = 0; i < 4096; i++)
            {
                var dm = NewDevMode();
                if (!NativeMethods.EnumDisplaySettings(deviceName, i, ref dm)) break;

                var m = FromDevMode(dm);
                if (!m.IsValid || m.Bpp < 32 || m.Hz <= 0) continue;
                if (!seen.Add((m.Width, m.Height, m.Hz))) continue;
                list.Add(m);
            }

            list.Sort((a, b) =>
            {
                int c = b.Pixels.CompareTo(a.Pixels);
                if (c != 0) return c;
                c = b.Width.CompareTo(a.Width);
                return c != 0 ? c : b.Hz.CompareTo(a.Hz);
            });
            return list;
        }

        /// <summary>Vérifie qu'un mode est acceptable sans rien changer à l'écran.</summary>
        public static int Test(string deviceName, DisplayMode mode) => Change(deviceName, mode, NativeMethods.CDS_TEST);

        /// <summary>Applique un mode. Renvoie 0 en cas de succès, sinon un code DISP_CHANGE_*.</summary>
        public static int Apply(string deviceName, DisplayMode mode) => Change(deviceName, mode, NativeMethods.CDS_UPDATEREGISTRY);

        static int Change(string deviceName, DisplayMode mode, uint flags)
        {
            if (string.IsNullOrEmpty(deviceName) || !mode.IsValid) return NativeMethods.DISP_CHANGE_BADPARAM;

            // On part du mode courant pour conserver tous les champs qu'on ne touche pas.
            var dm = NewDevMode();
            if (!NativeMethods.EnumDisplaySettings(deviceName, NativeMethods.ENUM_CURRENT_SETTINGS, ref dm))
                return NativeMethods.DISP_CHANGE_FAILED;

            dm.dmPelsWidth = (uint)mode.Width;
            dm.dmPelsHeight = (uint)mode.Height;
            dm.dmDisplayFrequency = (uint)mode.Hz;
            dm.dmBitsPerPel = (uint)(mode.Bpp > 0 ? mode.Bpp : 32);
            dm.dmFields = NativeMethods.DM_PELSWIDTH | NativeMethods.DM_PELSHEIGHT
                        | NativeMethods.DM_DISPLAYFREQUENCY | NativeMethods.DM_BITSPERPEL;

            try
            {
                return NativeMethods.ChangeDisplaySettingsEx(deviceName, ref dm, IntPtr.Zero, flags, IntPtr.Zero);
            }
            catch
            {
                return NativeMethods.DISP_CHANGE_FAILED;
            }
        }

        static NativeMethods.DEVMODE NewDevMode()
        {
            var dm = new NativeMethods.DEVMODE
            {
                dmDeviceName = string.Empty,
                dmFormName = string.Empty
            };
            dm.dmSize = (ushort)System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.DEVMODE));
            return dm;
        }

        static DisplayMode FromDevMode(NativeMethods.DEVMODE dm) => new DisplayMode(
            (int)dm.dmPelsWidth, (int)dm.dmPelsHeight, (int)dm.dmDisplayFrequency, (int)dm.dmBitsPerPel,
            (dm.dmDisplayFlags & NativeMethods.DM_INTERLACED) != 0);

        /// <summary>Proportions lisibles d'une définition : 16:9, 21:9, 4:3…</summary>
        public static string Ratio(int w, int h)
        {
            if (w <= 0 || h <= 0) return "";
            double r = (double)w / h;
            if (Math.Abs(r - 16.0 / 9) < 0.012) return "16:9";
            if (Math.Abs(r - 16.0 / 10) < 0.012) return "16:10";
            if (Math.Abs(r - 4.0 / 3) < 0.012) return "4:3";
            if (Math.Abs(r - 5.0 / 4) < 0.012) return "5:4";
            if (Math.Abs(r - 3.0 / 2) < 0.012) return "3:2";
            if (Math.Abs(r - 64.0 / 27) < 0.030) return "21:9";
            if (Math.Abs(r - 32.0 / 9) < 0.030) return "32:9";
            int g = Gcd(w, h);
            return $"{w / g}:{h / g}";
        }

        static int Gcd(int a, int b) { while (b != 0) { (a, b) = (b, a % b); } return a == 0 ? 1 : a; }
    }
}

namespace TacticalColor.Services
{
    /// <summary>Une définition proposée dans la liste déroulante (une seule par taille).</summary>
    public sealed class ResolutionItem
    {
        public int Width { get; init; }
        public int Height { get; init; }
        public string Label { get; init; } = "";
    }

    /// <summary>Une fréquence proposée pour la définition choisie.</summary>
    public sealed class RateItem
    {
        public int Hz { get; init; }
        public string Label { get; init; } = "";
    }
}
