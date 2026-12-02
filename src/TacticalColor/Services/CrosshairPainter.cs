using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>
    /// Dessine le viseur dans un Canvas, en pixels écran réels. Utilisé par la fenêtre
    /// superposée et par l'aperçu de la page Viseur, afin que les deux soient identiques.
    /// </summary>
    public static class CrosshairPainter
    {
        const double Diag = 0.70710678;   // 1 / racine de 2

        /// <summary>
        /// Vide le canvas et y redessine le viseur centré sur (cx, cy), exprimés en pixels écran.
        /// Le canvas doit déjà porter la mise à l'échelle inverse du DPI (voir <see cref="DeviceScale"/>).
        /// </summary>
        public static void Paint(Canvas host, CrosshairSettings s, double cx, double cy)
        {
            host.Children.Clear();
            host.Opacity = Math.Clamp(s.Opacity / 100.0, 0.05, 1.0);

            var colour = Parse(s.Colour);
            double outline = s.Outline ? Math.Max(1.0, Math.Round(s.Thickness / 3.0)) : 0.0;

            // Deux passes : le contour noir dessous, la couleur par-dessus.
            if (outline > 0) Pass(host, s, cx, cy, new SolidColorBrush(Colors.Black), outline);
            Pass(host, s, cx, cy, new SolidColorBrush(colour), 0);
        }

        static void Pass(Canvas host, CrosshairSettings s, double cx, double cy, Brush brush, double grow)
        {
            double len = s.Size, th = s.Thickness, gap = s.Gap, dot = s.DotSize;

            switch (s.Shape)
            {
                case CrosshairShape.Dot:
                    Disc(host, brush, cx, cy, dot / 2, grow);
                    break;

                case CrosshairShape.Cross:
                    Branches(host, brush, cx, cy, len, th, gap, grow, top: true);
                    break;

                case CrosshairShape.CrossDot:
                    Branches(host, brush, cx, cy, len, th, gap, grow, top: true);
                    Disc(host, brush, cx, cy, dot / 2, grow);
                    break;

                case CrosshairShape.T:
                    Branches(host, brush, cx, cy, len, th, gap, grow, top: false);
                    break;

                case CrosshairShape.Circle:
                    Ring(host, brush, cx, cy, Math.Max(1, len), th, grow);
                    break;

                case CrosshairShape.CircleDot:
                    Ring(host, brush, cx, cy, Math.Max(1, len), th, grow);
                    Disc(host, brush, cx, cy, dot / 2, grow);
                    break;

                case CrosshairShape.Hollow:
                    Hollow(host, brush, cx, cy, len, th, grow);
                    break;

                case CrosshairShape.HollowDot:
                    Hollow(host, brush, cx, cy, len, th, grow);
                    Disc(host, brush, cx, cy, dot / 2, grow);
                    break;

                case CrosshairShape.X:
                    for (int i = 0; i < 4; i++)
                    {
                        double ux = (i == 0 || i == 3) ? -Diag : Diag;
                        double uy = (i == 0 || i == 1) ? -Diag : Diag;
                        double inner = Math.Max(0, gap - grow);
                        double x1 = cx + ux * inner, y1 = cy + uy * inner;
                        double x2 = cx + ux * (gap + len + grow), y2 = cy + uy * (gap + len + grow);
                        Seg(host, brush, x1, y1, x2, y2, th, grow);
                    }
                    break;
            }
        }

        /// <summary>Branches horizontales et verticales, avec un vide au centre.</summary>
        static void Branches(Canvas host, Brush brush, double cx, double cy,
                             double len, double th, double gap, double grow, bool top)
        {
            Bar(host, brush, cx - gap - len, cy - th / 2, len, th, grow);   // gauche
            Bar(host, brush, cx + gap, cy - th / 2, len, th, grow);         // droite
            if (top) Bar(host, brush, cx - th / 2, cy - gap - len, th, len, grow);
            Bar(host, brush, cx - th / 2, cy + gap, th, len, grow);         // bas
        }

        /// <summary>
        /// Croix creuse : le contour d'une croix, l'intérieur reste vide. « Épaisseur » devient
        /// ici la largeur des branches, et le trait du contour en fait le quart.
        /// </summary>
        static void Hollow(Canvas host, Brush brush, double cx, double cy, double len, double th, double grow)
        {
            // Le contour noir epaissit le trait au lieu d'agrandir la forme : il encadre
            // alors le trait de couleur des deux cotes.
            double t = Math.Max(0.5, th / 2);             // demi-largeur d'une branche
            double a = Math.Max(1, len);                  // longueur d'une branche
            double e = t + a;                             // demi-envergure totale

            var pts = new PointCollection(12)
            {
                new Point(cx - t, cy - e), new Point(cx + t, cy - e),
                new Point(cx + t, cy - t), new Point(cx + e, cy - t),
                new Point(cx + e, cy + t), new Point(cx + t, cy + t),
                new Point(cx + t, cy + e), new Point(cx - t, cy + e),
                new Point(cx - t, cy + t), new Point(cx - e, cy + t),
                new Point(cx - e, cy - t), new Point(cx - t, cy - t),
            };

            host.Children.Add(new Polygon
            {
                Points = pts,
                Stroke = brush,
                StrokeThickness = Math.Max(1.0, Math.Round(th / 4)) + grow * 2,
                StrokeLineJoin = PenLineJoin.Miter,
                Fill = null,
                IsHitTestVisible = false
            });
        }

        static void Bar(Canvas host, Brush brush, double x, double y, double w, double h, double grow)
        {
            var r = new Rectangle
            {
                Width = Math.Max(0.5, w + grow * 2),
                Height = Math.Max(0.5, h + grow * 2),
                Fill = brush,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(r, x - grow);
            Canvas.SetTop(r, y - grow);
            host.Children.Add(r);
        }

        static void Disc(Canvas host, Brush brush, double cx, double cy, double radius, double grow)
        {
            double r = Math.Max(0.4, radius + grow);
            var e = new Ellipse { Width = r * 2, Height = r * 2, Fill = brush, IsHitTestVisible = false };
            Canvas.SetLeft(e, cx - r);
            Canvas.SetTop(e, cy - r);
            host.Children.Add(e);
        }

        static void Ring(Canvas host, Brush brush, double cx, double cy, double radius, double stroke, double grow)
        {
            var e = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                Stroke = brush,
                StrokeThickness = Math.Max(0.5, stroke + grow * 2),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(e, cx - radius);
            Canvas.SetTop(e, cy - radius);
            host.Children.Add(e);
        }

        static void Seg(Canvas host, Brush brush, double x1, double y1, double x2, double y2, double stroke, double grow)
        {
            var l = new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = brush,
                StrokeThickness = Math.Max(0.5, stroke + grow * 2),
                StrokeStartLineCap = PenLineCap.Flat,
                StrokeEndLineCap = PenLineCap.Flat,
                IsHitTestVisible = false
            };
            host.Children.Add(l);
        }

        /// <summary>
        /// Échelle d'affichage de Windows (1.0 à 100 %, 1.5 à 150 %). Le canvas est réduit de
        /// cette valeur pour que « 2 pixels » dans les réglages fassent bien 2 pixels sur la dalle.
        /// </summary>
        public static double DeviceScale(Visual v)
        {
            try
            {
                var dpi = VisualTreeHelper.GetDpi(v);
                return dpi.DpiScaleX > 0.1 ? dpi.DpiScaleX : 1.0;
            }
            catch { return 1.0; }
        }

        /// <summary>Convertit « #RRGGBB » en couleur. Retombe sur le cyan de l'application si la valeur est invalide.</summary>
        public static Color Parse(string? hex)
        {
            var n = CrosshairSettings.Normalise(hex);
            if (n == null) return Color.FromRgb(0x22, 0xD3, 0xEE);
            byte r = Convert.ToByte(n.Substring(1, 2), 16);
            byte g = Convert.ToByte(n.Substring(3, 2), 16);
            byte b = Convert.ToByte(n.Substring(5, 2), 16);
            return Color.FromRgb(r, g, b);
        }
    }
}
