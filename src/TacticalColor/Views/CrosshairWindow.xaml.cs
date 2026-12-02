using System;
using System.Windows;
using System.Windows.Interop;
using TacticalColor.Core;
using TacticalColor.Native;
using TacticalColor.Services;

namespace TacticalColor.Views
{
    /// <summary>
    /// Fenêtre transparente posée au-dessus d'un écran, qui ne fait que dessiner le viseur.
    /// Elle ne prend jamais le focus et la souris la traverse (WS_EX_TRANSPARENT).
    /// </summary>
    public partial class CrosshairWindow : Window
    {
        int _x, _y, _w, _h;
        bool _styled;

        public CrosshairWindow()
        {
            InitializeComponent();
            SourceInitialized += (_, _) => ApplyExtendedStyles();
        }

        /// <summary>Rend la fenêtre invisible aux clics et absente d'Alt+Tab.</summary>
        void ApplyExtendedStyles()
        {
            if (_styled) return;
            try
            {
                var h = new WindowInteropHelper(this).Handle;
                if (h == IntPtr.Zero) return;
                int ex = NativeMethods.GetWindowLong(h, NativeMethods.GWL_EXSTYLE);
                ex |= NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_LAYERED
                    | NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
                NativeMethods.SetWindowLong(h, NativeMethods.GWL_EXSTYLE, ex);
                _styled = true;
            }
            catch { /* la fenêtre reste affichée, simplement cliquable : jamais bloquant */ }
        }

        /// <summary>
        /// Place la fenêtre exactement sur l'écran voulu (coordonnées en pixels écran, pas en
        /// unités WPF), puis redessine le viseur.
        /// </summary>
        public void Apply(int x, int y, int w, int h, CrosshairSettings s)
        {
            _x = x; _y = y; _w = Math.Max(1, w); _h = Math.Max(1, h);
            Place();
            Redraw(s);
        }

        void Place()
        {
            try
            {
                var handle = new WindowInteropHelper(this).Handle;
                if (handle == IntPtr.Zero) return;
                ApplyExtendedStyles();
                NativeMethods.SetWindowPos(handle, NativeMethods.HWND_TOPMOST, _x, _y, _w, _h,
                    NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            }
            catch { }
        }

        /// <summary>Redessine sans rien recréer : c'est ce qui est appelé à chaque mouvement de curseur.</summary>
        public void Redraw(CrosshairSettings s)
        {
            double scale = CrosshairPainter.DeviceScale(this);
            DpiScale.ScaleX = 1.0 / scale;
            DpiScale.ScaleY = 1.0 / scale;

            double cx = _w / 2.0 + s.OffsetX;
            double cy = _h / 2.0 + s.OffsetY;
            CrosshairPainter.Paint(Host, s, cx, cy);
        }

        /// <summary>Remet la fenêtre au premier plan si un jeu lui est passé devant.</summary>
        public void Reassert() => Place();
    }
}
