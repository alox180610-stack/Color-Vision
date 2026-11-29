using System;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>
    /// Aperçu calculé sur CPU à partir d'une image de test intégrée. Ce n'est PAS une capture de l'écran ni du jeu.
    /// </summary>
    public static class PreviewRenderer
    {
        public const int W = 384, H = 216;

        public static BitmapSource Render(ColorPipeline? pipe, bool ideal)
        {
            var px = new byte[W * H * 4];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    var (r, g, b) = Scene(x, y);
                    if (pipe != null) (r, g, b) = ideal ? pipe.TransformIdeal(r, g, b) : pipe.TransformDisplay(r, g, b);
                    int i = (y * W + x) * 4;
                    px[i] = (byte)Math.Round(Math.Clamp(b, 0, 1) * 255);
                    px[i + 1] = (byte)Math.Round(Math.Clamp(g, 0, 1) * 255);
                    px[i + 2] = (byte)Math.Round(Math.Clamp(r, 0, 1) * 255);
                    px[i + 3] = 255;
                }
            var bmp = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, px, W * 4);
            bmp.Freeze();
            return bmp;
        }

        static readonly (double, double, double)[] Patches =
        {
            (0.85, 0.12, 0.12), (0.12, 0.70, 0.22), (0.15, 0.25, 0.85), (0.10, 0.75, 0.80),
            (0.80, 0.15, 0.75), (0.90, 0.85, 0.15), (0.87, 0.67, 0.55), (0.45, 0.31, 0.26),
        };

        static (double, double, double) Scene(int x, int y)
        {
            double u = x / (double)(W - 1), v = y / (double)(H - 1);
            if (v < 0.18) return (u, u, u);                                   // rampe de gris
            if (v < 0.38) { var p = Patches[Math.Min(7, (int)(u * 8))]; return p; } // patchs de couleur
            if (v < 0.70) return Hsv(u * 360, 0.85, 1.0 - (v - 0.38) / 0.32 * 0.9); // teintes x luminosité
            // bande basse : détail dans les ombres (16 marches de 0 à 0.15)
            int step = Math.Min(15, (int)(u * 16));
            double s = step / 15.0 * 0.15;
            return v < 0.85 ? (s, s, s) : (s * 0.4, s, s * 0.5);
        }

        static (double, double, double) Hsv(double h, double s, double v)
        {
            double c = v * s, hp = h / 60.0, xx = c * (1 - Math.Abs(hp % 2 - 1)), m = v - c;
            double r, g, b;
            if (hp < 1) (r, g, b) = (c, xx, 0);
            else if (hp < 2) (r, g, b) = (xx, c, 0);
            else if (hp < 3) (r, g, b) = (0, c, xx);
            else if (hp < 4) (r, g, b) = (0, xx, c);
            else if (hp < 5) (r, g, b) = (xx, 0, c);
            else (r, g, b) = (c, 0, xx);
            return (r + m, g + m, b + m);
        }
    }
}
