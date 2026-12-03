using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TacticalColor.Services
{
    /// <summary>
    /// Photo de profil : lecture, recadrage au carré, réduction et enregistrement en PNG
    /// dans le dossier de l'application. Rien n'est envoyé nulle part.
    /// </summary>
    public static class AvatarService
    {
        /// <summary>Côté du PNG enregistré, en pixels.</summary>
        public const int Side = 160;

        public static bool Exists
        {
            get { try { return File.Exists(AppPaths.Avatar); } catch { return false; } }
        }

        /// <summary>
        /// Charge la photo enregistrée. Le fichier est lu entièrement en mémoire puis relâché,
        /// sinon Windows le garderait verrouillé et on ne pourrait plus le remplacer.
        /// </summary>
        public static BitmapImage? Load()
        {
            try
            {
                if (!File.Exists(AppPaths.Avatar)) return null;
                var bytes = File.ReadAllBytes(AppPaths.Avatar);
                using var ms = new MemoryStream(bytes);

                var img = new BitmapImage();
                img.BeginInit();
                img.CacheOption = BitmapCacheOption.OnLoad;
                img.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                img.StreamSource = ms;
                img.EndInit();
                img.Freeze();
                return img;
            }
            catch { return null; }
        }

        /// <summary>
        /// Prend une image quelconque, garde le carré du centre, la réduit à 160 px et
        /// l'enregistre. Renvoie faux si le fichier n'est pas une image lisible.
        /// </summary>
        public static bool SaveFrom(string sourcePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath)) return false;

                var bytes = File.ReadAllBytes(sourcePath);
                using var ms = new MemoryStream(bytes);

                var src = new BitmapImage();
                src.BeginInit();
                src.CacheOption = BitmapCacheOption.OnLoad;
                src.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                src.StreamSource = ms;
                src.EndInit();

                if (src.PixelWidth < 4 || src.PixelHeight < 4) return false;

                // carré du centre
                int side = Math.Min(src.PixelWidth, src.PixelHeight);
                var crop = new CroppedBitmap(src,
                    new Int32Rect((src.PixelWidth - side) / 2, (src.PixelHeight - side) / 2, side, side));

                // réduction
                double k = Side / (double)side;
                BitmapSource final = Math.Abs(k - 1.0) < 0.001
                    ? crop
                    : new TransformedBitmap(crop, new ScaleTransform(k, k));

                AppPaths.Ensure();
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(final));

                var tmp = AppPaths.Avatar + ".tmp";
                using (var fs = File.Create(tmp)) encoder.Save(fs);
                File.Move(tmp, AppPaths.Avatar, true);
                return true;
            }
            catch { return false; }
        }

        public static void Remove()
        {
            try { if (File.Exists(AppPaths.Avatar)) File.Delete(AppPaths.Avatar); } catch { }
        }
    }
}
