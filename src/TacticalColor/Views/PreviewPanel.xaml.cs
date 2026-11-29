using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace TacticalColor.Views
{
    /// <summary>Aperçu avant / après : l'image « après » est découpée à la position de la barre.</summary>
    public partial class PreviewPanel : UserControl
    {
        double _split = 0.5;

        public PreviewPanel()
        {
            InitializeComponent();
            Loaded += (_, _) => ApplySplit();
        }

        void Host_SizeChanged(object sender, SizeChangedEventArgs e) => ApplySplit();

        void Host_Down(object sender, MouseButtonEventArgs e)
        {
            CompareHost.CaptureMouse();
            SetFromMouse(e.GetPosition(CompareHost).X);
        }

        void Host_Move(object sender, MouseEventArgs e)
        {
            if (CompareHost.IsMouseCaptured) SetFromMouse(e.GetPosition(CompareHost).X);
        }

        void Host_Up(object sender, MouseButtonEventArgs e) => CompareHost.ReleaseMouseCapture();

        void SetFromMouse(double x)
        {
            double w = CompareHost.ActualWidth;
            if (w <= 0) return;
            _split = Math.Clamp(x / w, 0, 1);
            ApplySplit();
        }

        void ApplySplit()
        {
            double w = CompareHost.ActualWidth, h = CompareHost.ActualHeight;
            if (w <= 0 || h <= 0) return;
            double x = Math.Clamp(_split, 0, 1) * w;
            AfterImg.Clip = new RectangleGeometry(new Rect(x, 0, Math.Max(0, w - x), h));
            SplitLine.Margin = new Thickness(x - 1, 0, 0, 0);
            SplitKnob.Margin = new Thickness(x - 12, 0, 0, 0);
        }
    }
}
