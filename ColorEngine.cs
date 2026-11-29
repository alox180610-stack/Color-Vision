using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>Calcule et applique réellement les réglages (rampe par écran + matrice globale), et sait tout restaurer.</summary>
    public sealed class ColorEngine : IDisposable
    {
        readonly DisplayService _display = new();
        public LutLibrary Luts { get; } = new();
        public ObservableCollection<MonitorInfo> Monitors { get; } = new();
        public bool FiltersEnabled { get; set; } = true;
        public bool MagnificationAvailable => _display.MagnificationAvailable;
        /// <summary>true si le dernier arrêt n'était pas propre : les rampes « d'origine » lues peuvent être les nôtres.</summary>
        public bool UncleanLastExit { get; set; }

        /// <summary>Détecte les écrans ; conserve les réglages des écrans déjà connus.</summary>
        public List<MonitorInfo> Detect(IDictionary<string, MonitorState> saved)
        {
            var found = _display.Enumerate();
            foreach (var m in found)
            {
                if (UncleanLastExit) m.OriginalRamp = ColorPipeline.IdentityRamp();
                var prev = Monitors.FirstOrDefault(x => x.Key == m.Key);
                if (prev != null) { m.OriginalRamp = prev.OriginalRamp ?? m.OriginalRamp; m.Settings.CopyFrom(prev.Settings); m.Enabled = prev.Enabled; }
                else if (saved.TryGetValue(m.Key, out var st)) { m.Settings.CopyFrom(st.Settings); m.Enabled = st.Enabled; }
            }
            return found;
        }

        public void Apply(MonitorInfo m)
        {
            if (!FiltersEnabled || !m.Enabled)
            {
                bool ok = _display.RestoreRamp(m.DeviceName, m.OriginalRamp);
                m.LastRamp = null;
                m.Status = FiltersEnabled ? "Filtres désactivés pour cet écran" : "Filtres désactivés (global)";
                if (!ok) m.Status += " (restauration refusée par Windows)";
            }
            else
            {
                var pipe = new ColorPipeline(m.Settings, Luts.Get(m.Settings.LutFile));
                var ramp = pipe.BuildRamp();
                var (ok, strength, msg) = _display.ApplyRamp(m.DeviceName, ramp);
                m.LastRamp = ok ? ramp : null;
                m.Status = msg;
            }
            ApplyMatrix();
        }

        public void ApplyAll() { foreach (var m in Monitors) Apply(m); }

        /// <summary>Remet la même rampe (certains jeux/pilotes la réinitialisent). Ne recalcule rien.</summary>
        public void Reassert()
        {
            if (!FiltersEnabled) return;
            foreach (var m in Monitors)
                if (m.Enabled && m.LastRamp != null) _display.ApplyRamp(m.DeviceName, m.LastRamp);
        }

        /// <summary>La saturation passe par l'API Magnification, globale au bureau : on utilise l'écran principal comme référence.</summary>
        void ApplyMatrix()
        {
            float[]? matrix = null;
            var primary = Monitors.FirstOrDefault(x => x.IsPrimary) ?? Monitors.FirstOrDefault();
            if (FiltersEnabled && primary != null && primary.Enabled)
                matrix = new ColorPipeline(primary.Settings, Luts.Get(primary.Settings.LutFile)).BuildMatrix5x5();
            _display.SetColorMatrix(matrix);
        }

        /// <summary>Restaure les rampes lues au démarrage et neutralise la saturation.</summary>
        public void RestoreOriginal()
        {
            foreach (var m in Monitors) { _display.RestoreRamp(m.DeviceName, m.OriginalRamp); m.LastRamp = null; m.Status = "Rampe d'origine restaurée"; }
            _display.SetColorMatrix(null);
        }

        /// <summary>Rampe linéaire neutre (comportement Windows par défaut sans calibrage logiciel) et saturation neutre.</summary>
        public void ResetLinear()
        {
            foreach (var m in Monitors) { _display.RestoreRamp(m.DeviceName, null); m.LastRamp = null; m.Status = "Rampe linéaire Windows"; }
            _display.SetColorMatrix(null);
        }

        public void Dispose()
        {
            try { RestoreOriginal(); } catch { }
            _display.Dispose();
        }
    }
}
