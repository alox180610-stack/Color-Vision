using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using TacticalColor.Core;
using TacticalColor.Native;
using static TacticalColor.Native.NativeMethods;

namespace TacticalColor.Services
{
    /// <summary>Détection des écrans, lecture/écriture de la rampe gamma par écran, et effet couleur global (Magnification).</summary>
    public sealed class DisplayService : IDisposable
    {
        bool _magOk;

        public DisplayService()
        {
            try { _magOk = MagInitialize(); } catch { _magOk = false; }
        }

        public bool MagnificationAvailable => _magOk;

        public List<MonitorInfo> Enumerate()
        {
            var list = new List<MonitorInfo>();
            for (uint i = 0; ; i++)
            {
                var ad = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
                if (!EnumDisplayDevices(null, i, ref ad, 0)) break;
                if ((ad.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) == 0) continue;

                string name = ad.DeviceString, hw = ad.DeviceName;
                var mon = new DISPLAY_DEVICE { cb = Marshal.SizeOf<DISPLAY_DEVICE>() };
                if (EnumDisplayDevices(ad.DeviceName, 0, ref mon, 0))
                {
                    var (hwId, edidName) = EdidReader.Read(mon.DeviceID);
                    name = edidName ?? mon.DeviceString;
                    if (hwId != null) hw = hwId + "|" + ad.DeviceName;
                    else hw = ad.DeviceName;
                }

                var dm = new DEVMODE { dmSize = (ushort)Marshal.SizeOf<DEVMODE>() };
                EnumDisplaySettings(ad.DeviceName, ENUM_CURRENT_SETTINGS, ref dm);

                var info = new MonitorInfo
                {
                    DeviceName = ad.DeviceName,
                    Key = hw,
                    Name = name,
                    Adapter = ad.DeviceString,
                    IsPrimary = (ad.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0,
                    X = dm.dmPositionX,
                    Y = dm.dmPositionY,
                    Width = (int)dm.dmPelsWidth,
                    Height = (int)dm.dmPelsHeight,
                    RefreshHz = (int)dm.dmDisplayFrequency,
                };
                info.OriginalRamp = ReadRamp(ad.DeviceName);
                list.Add(info);
            }
            return list;
        }

        public ushort[]? ReadRamp(string deviceName)
        {
            IntPtr dc = CreateDC("DISPLAY", deviceName, null, IntPtr.Zero);
            if (dc == IntPtr.Zero) return null;
            try
            {
                var ramp = new ushort[768];
                return GetDeviceGammaRamp(dc, ramp) ? ramp : null;
            }
            finally { DeleteDC(dc); }
        }

        /// <summary>
        /// Applique la rampe. Windows refuse les rampes trop éloignées de la ligne droite : on réessaie alors en
        /// atténuant progressivement vers l'identité, et on renvoie l'intensité réellement obtenue (1.0 = 100 %).
        /// </summary>
        public (bool ok, double strength, string message) ApplyRamp(string deviceName, ushort[] ramp)
        {
            IntPtr dc = CreateDC("DISPLAY", deviceName, null, IntPtr.Zero);
            if (dc == IntPtr.Zero) return (false, 0, Loc.I.ErrGdi);
            try
            {
                var id = ColorPipeline.IdentityRamp();
                double t = 1.0;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    var r = new ushort[768];
                    for (int i = 0; i < 768; i++) r[i] = (ushort)Math.Round(id[i] + (ramp[i] - id[i]) * t);
                    if (SetDeviceGammaRamp(dc, r))
                        return (true, t, t >= 0.999 ? Loc.I.StApplied : Loc.I.StAppliedPartial(t * 100));
                    t *= 0.85;
                }
                return (false, 0, Loc.I.ErrRampRefused);
            }
            finally { DeleteDC(dc); }
        }

        public bool RestoreRamp(string deviceName, ushort[]? ramp)
            => ApplyRamp(deviceName, ramp ?? ColorPipeline.IdentityRamp()).ok;

        /// <summary>Effet couleur global (saturation). null = neutre. S'applique à tout le bureau, pas par écran.</summary>
        public bool SetColorMatrix(float[]? matrix)
        {
            if (!_magOk) return false;
            var eff = new MAGCOLOREFFECT { transform = matrix ?? Identity5x5() };
            try { return MagSetFullscreenColorEffect(ref eff); } catch { return false; }
        }

        static float[] Identity5x5()
        {
            var m = new float[25];
            for (int i = 0; i < 5; i++) m[i * 6] = 1;
            return m;
        }

        public void Dispose()
        {
            if (!_magOk) return;
            try { SetColorMatrix(null); MagUninitialize(); } catch { }
            _magOk = false;
        }
    }
}
