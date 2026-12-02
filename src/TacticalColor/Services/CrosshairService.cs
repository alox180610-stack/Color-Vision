using System;
using System.Collections.Generic;
using System.Windows.Threading;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>Zone d'un écran en pixels écran.</summary>
    public readonly struct ScreenRect
    {
        public ScreenRect(int x, int y, int w, int h) { X = x; Y = y; W = w; H = h; }
        public int X { get; }
        public int Y { get; }
        public int W { get; }
        public int H { get; }
    }

    /// <summary>
    /// Crée, déplace et détruit les fenêtres de viseur. Quand le viseur est éteint,
    /// aucune fenêtre n'existe et aucun minuteur ne tourne : l'application ne fait rien.
    /// </summary>
    public sealed class CrosshairService : IDisposable
    {
        readonly CrosshairSettings _settings;
        readonly Func<List<ScreenRect>> _targets;
        readonly List<Views.CrosshairWindow> _windows = new();
        readonly DispatcherTimer _onTop;
        bool _disposed;

        public CrosshairService(CrosshairSettings settings, Func<List<ScreenRect>> targets)
        {
            _settings = settings;
            _targets = targets;
            // Un jeu peut passer devant une fenêtre « toujours au-dessus » : on se remet
            // au premier plan de temps en temps. Deux secondes suffisent et ne coûtent rien.
            _onTop = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(2) };
            _onTop.Tick += (_, _) => { foreach (var w in _windows) w.Reassert(); };
        }

        public int WindowCount => _windows.Count;

        /// <summary>Met les fenêtres en accord avec les réglages et les écrans détectés.</summary>
        public void Refresh()
        {
            if (_disposed) return;

            List<ScreenRect> rects;
            try { rects = _settings.Enabled ? _targets() : new List<ScreenRect>(); }
            catch { rects = new List<ScreenRect>(); }

            while (_windows.Count > rects.Count)
            {
                var last = _windows[_windows.Count - 1];
                _windows.RemoveAt(_windows.Count - 1);
                try { last.Close(); } catch { }
            }

            while (_windows.Count < rects.Count)
            {
                var w = new Views.CrosshairWindow();
                _windows.Add(w);
                try { w.Show(); } catch { }
            }

            for (int i = 0; i < rects.Count; i++)
            {
                var r = rects[i];
                try { _windows[i].Apply(r.X, r.Y, r.W, r.H, _settings); } catch { }
            }

            if (_windows.Count > 0) { if (!_onTop.IsEnabled) _onTop.Start(); }
            else _onTop.Stop();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _onTop.Stop();
            foreach (var w in _windows)
                try { w.Close(); } catch { }
            _windows.Clear();
        }
    }
}
