using System;
using System.Collections.Generic;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>Un écran détecté + ses réglages indépendants.</summary>
    public sealed class MonitorInfo : ObservableObject
    {
        string _status = Loc.I.StatusNotApplied;
        bool _enabled = true;

        public string DeviceName { get; init; } = "";      // \\.\DISPLAY1
        public string Key { get; init; } = "";             // identifiant stable (id PnP + nom de device)
        public string Name { get; init; } = "";            // nom EDID (ex. MSI MAG 274CXF) ou nom Windows
        public string Adapter { get; init; } = "";         // carte graphique
        public bool IsPrimary { get; init; }
        public int X { get; init; }            // position du coin haut-gauche sur le bureau
        public int Y { get; init; }
        public int Width { get; init; }
        public int Height { get; init; }
        public int RefreshHz { get; init; }
        public ColorSettings Settings { get; } = new();
        public ushort[]? OriginalRamp { get; set; }
        public ushort[]? LastRamp { get; set; }

        public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }
        public string Status { get => _status; set => Set(ref _status, value); }

        public string Title => (IsPrimary ? Loc.I.PrimaryPrefix : "") + Name;
        public string Details => $"{Width}×{Height} · {RefreshHz} Hz · {DeviceName}";
    }

    public sealed class Profile : ObservableObject
    {
        string _name = "", _description = "";
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get => _name; set => Set(ref _name, value); }
        public string Description { get => _description; set => Set(ref _description, value); }
        public ColorSettings Settings { get; set; } = new();
        /// <summary>Contenu .cube embarqué lors d'un export, afin que le profil soit autonome.</summary>
        public string? EmbeddedLutName { get; set; }
        public string? EmbeddedLutCube { get; set; }
    }

    public sealed class HotkeyBinding : ObservableObject
    {
        bool _ctrl, _alt, _shift, _win;
        string _key = "None";
        public bool Ctrl { get => _ctrl; set { Set(ref _ctrl, value); Raise(nameof(Display)); } }
        public bool Alt { get => _alt; set { Set(ref _alt, value); Raise(nameof(Display)); } }
        public bool Shift { get => _shift; set { Set(ref _shift, value); Raise(nameof(Display)); } }
        public bool Win { get => _win; set { Set(ref _win, value); Raise(nameof(Display)); } }
        public string Key { get => _key; set { Set(ref _key, value); Raise(nameof(Display)); } }

        public string Display
        {
            get
            {
                if (Key == "None") return Loc.I.HkNone;
                var l = new List<string>();
                if (Ctrl) l.Add("Ctrl"); if (Alt) l.Add("Alt"); if (Shift) l.Add(Loc.I.KeyShift); if (Win) l.Add("Win");
                l.Add(Key);
                return string.Join(" + ", l);
            }
        }

        public static HotkeyBinding Make(string key, bool ctrl = true, bool alt = true, bool shift = false)
            => new() { Key = key, Ctrl = ctrl, Alt = alt, Shift = shift };
    }

    public sealed class MonitorState
    {
        public ColorSettings Settings { get; set; } = new();
        public bool Enabled { get; set; } = true;
    }

    public sealed class AppState
    {
        public bool FiltersEnabled { get; set; } = true;
        public bool MinimizeToTray { get; set; } = true;
        public int ReapplySeconds { get; set; } = 3;
        /// <summary>Petit son joué quand l'application s'ouvre.</summary>
        public bool StartupSound { get; set; } = true;
        /// <summary>« fr », « en », ou null tant que l'utilisateur n'a pas choisi.</summary>
        public string? Language { get; set; }
        /// <summary>Version des profils d'usine déjà installés (sert à remplacer les anciens une seule fois).</summary>
        public int ProfilesVersion { get; set; }
        public string? SelectedMonitorKey { get; set; }
        public string? ActiveProfileId { get; set; }
        public HotkeyBinding ToggleHotkey { get; set; } = HotkeyBinding.Make("F9");
        public HotkeyBinding NextProfileHotkey { get; set; } = HotkeyBinding.Make("F10");
        public HotkeyBinding OpenHotkey { get; set; } = HotkeyBinding.Make("F11");
        public HotkeyBinding CrosshairHotkey { get; set; } = HotkeyBinding.Make("F8");
        /// <summary>Profil local : pseudo et photo, enregistrés sur cette machine.</summary>
        public UserProfile Profile { get; set; } = new();
        /// <summary>Viseur superposé (fenêtre transparente au-dessus de l'écran).</summary>
        public CrosshairSettings Crosshair { get; set; } = new();
        public Dictionary<string, MonitorState> Monitors { get; set; } = new();
    }
}
