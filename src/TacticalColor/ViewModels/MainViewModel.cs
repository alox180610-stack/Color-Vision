using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using TacticalColor.Core;
using TacticalColor.Services;

namespace TacticalColor.ViewModels
{
    public sealed class MainViewModel : ObservableObject, IDisposable
    {
        readonly ColorEngine _engine = new();
        readonly StorageService _store = new();
        readonly AppState _state;
        readonly ColorSettings _fallback = new();
        readonly HashSet<MonitorInfo> _pending = new();
        readonly DispatcherTimer _applyTimer, _saveTimer, _reapplyTimer;
        HotkeyService? _hotkeys;
        CrosshairService? _crosshair;
        List<DisplayMode> _modes = new();
        ResolutionItem? _resolution;
        RateItem? _rate;
        string _resLine = "";
        bool _loadingModes;
        System.Windows.Media.ImageSource? _avatar;
        Window? _window;
        bool _previewDirty;
        MonitorInfo? _selected;
        Profile? _selectedProfile;
        string _status = Services.Loc.I.Ready, _profileName = "";
        bool _showIdeal, _refreshingLuts;
        BitmapSource? _before, _after;
        PreviewRenderer.SourceImage? _previewSource;

        public event Action? OpenRequested;

        /// <summary>Raccourci interne vers les textes traduits.</summary>
        static Services.Loc T => Services.Loc.I;
        /// <summary>Exposé aux écrans : {Binding Loc.MaClé}.</summary>
        public Services.Loc Loc => Services.Loc.I;

        public MainViewModel(bool uncleanLastExit)
        {
            _state = _store.LoadState();
            _engine.UncleanLastExit = uncleanLastExit;
            _engine.FiltersEnabled = _state.FiltersEnabled;
            foreach (var p in _store.LoadProfiles()) Profiles.Add(p);
            MigrateProfilesIfNeeded();
            SelectedProfile = Profiles.FirstOrDefault(p => p.Id == _state.ActiveProfileId) ?? Profiles.FirstOrDefault();

            _applyTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(30) };
            _applyTimer.Tick += (_, _) => FlushPending();
            _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(800) };
            _saveTimer.Tick += (_, _) => { _saveTimer.Stop(); SaveAll(); };
            _reapplyTimer = new DispatcherTimer();
            _reapplyTimer.Tick += (_, _) => _engine.Reassert();
            ConfigureReapply();

            _state.Crosshair.Changed += OnCrosshairChanged;
            _state.Profile.Changed += OnProfileChanged;
            ReloadAvatar();
            BuildCrosshairPresets();

            BuildCommands();
            RefreshLutList();
            DetectMonitors();

            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        }

        // ------------------------------------------------------------ état exposé
        public ObservableCollection<MonitorInfo> Monitors => _engine.Monitors;
        public ObservableCollection<Profile> Profiles { get; } = new();
        public ObservableCollection<string> LutNames { get; } = new();
        public bool MagnificationAvailable => _engine.MagnificationAvailable;
        public HotkeyBinding ToggleHotkey => _state.ToggleHotkey;
        public HotkeyBinding NextProfileHotkey => _state.NextProfileHotkey;
        public HotkeyBinding OpenHotkey => _state.OpenHotkey;
        public HotkeyBinding CrosshairHotkey => _state.CrosshairHotkey;

        /// <summary>Profil local : pseudo et photo. Rien n'est envoyé nulle part.</summary>
        public UserProfile Profile => _state.Profile;

        /// <summary>Photo de profil chargée, ou null s'il n'y en a pas.</summary>
        public System.Windows.Media.ImageSource? AvatarImage
        {
            get => _avatar;
            private set { if (Set(ref _avatar, value)) Raise(nameof(HasAvatar)); }
        }

        public bool HasAvatar => _avatar != null;

        /// <summary>Définitions proposées pour l'écran sélectionné.</summary>
        public ObservableCollection<ResolutionItem> Resolutions { get; } = new();
        /// <summary>Fréquences disponibles pour la définition choisie.</summary>
        public ObservableCollection<RateItem> Rates { get; } = new();

        public ResolutionItem? SelectedResolution
        {
            get => _resolution;
            set { if (Set(ref _resolution, value) && !_loadingModes) RebuildRates(_rate?.Hz); }
        }

        public RateItem? SelectedRate
        {
            get => _rate;
            set => Set(ref _rate, value);
        }

        /// <summary>Ligne « Actuel : 1920 × 1080 à 280 Hz » sous les listes.</summary>
        public string ResCurrentLine { get => _resLine; private set => Set(ref _resLine, value); }
        /// <summary>Réglages du viseur superposé, liés directement par la page Viseur.</summary>
        public CrosshairSettings Crosshair => _state.Crosshair;
        /// <summary>Viseurs tout prêts, reconstruits quand la langue change.</summary>
        public ObservableCollection<CrosshairPreset> CrosshairPresets { get; } = new();

        public MonitorInfo? SelectedMonitor
        {
            get => _selected;
            set
            {
                if (!Set(ref _selected, value)) return;
                Raise(nameof(Current)); Raise(nameof(SelectedLut)); Raise(nameof(LutInfo)); Raise(nameof(SelectedMonitorTitle));
                UpdatePreview();
                if (Crosshair.Target == CrosshairTarget.Selected) _crosshair?.Refresh();
                RebuildModes();
                if (value != null) { _state.SelectedMonitorKey = value.Key; ScheduleSave(); }
            }
        }

        /// <summary>Réglages de l'écran sélectionné (jamais null pour que les liaisons restent valides).</summary>
        public ColorSettings Current => _selected?.Settings ?? _fallback;
        public string SelectedMonitorTitle => _selected == null ? T.NoDisplay : _selected.Title;

        public Profile? SelectedProfile
        {
            get => _selectedProfile;
            set { if (Set(ref _selectedProfile, value) && value != null) ProfileName = value.Name; }
        }

        public string ProfileName { get => _profileName; set => Set(ref _profileName, value); }
        public string StatusText { get => _status; set => Set(ref _status, value); }
        public BitmapSource? BeforeImage { get => _before; private set => Set(ref _before, value); }
        public BitmapSource? AfterImage { get => _after; private set => Set(ref _after, value); }
        public bool ShowIdeal { get => _showIdeal; set { if (Set(ref _showIdeal, value)) UpdatePreview(); } }

        /// <summary>Petit son au démarrage de l'application.</summary>
        public bool StartupSound
        {
            get => _state.StartupSound;
            set { if (_state.StartupSound != value) { _state.StartupSound = value; Raise(); ScheduleSave(); } }
        }

        /// <summary>Phrase affichée sous l'aperçu : elle dit toujours d'où vient l'image.</summary>
        public string PreviewSourceNote => _previewSource == null
            ? T.PreviewNotePattern
            : T.PreviewNoteImage(_previewSource.FileName);

        public bool FiltersEnabled
        {
            get => _engine.FiltersEnabled;
            set
            {
                if (_engine.FiltersEnabled == value) return;
                _engine.FiltersEnabled = value;
                _state.FiltersEnabled = value;
                _engine.ApplyAll();
                ConfigureReapply();
                Raise(); UpdatePreview();
                StatusText = value ? T.FiltersEnabled : T.FiltersDisabled;
                ScheduleSave();
            }
        }

        /// <summary>« fr » ou « en ». Demandée une seule fois, au premier lancement.</summary>
        public string Language
        {
            get => _state.Language == "en" ? "en" : "fr";
            set
            {
                var v = value == "en" ? "en" : "fr";
                if (_state.Language == v) return;
                _state.Language = v;
                Services.Loc.I.Lang = v;
                BuildCrosshairPresets();   // les noms des préréglages suivent la langue
                RebuildModes();            // et la ligne « Actuel : … »
                Raise(); Raise(nameof(IsFrench)); Raise(nameof(IsEnglish)); Raise(nameof(Loc));
                ScheduleSave();
            }
        }

        public bool IsFrench { get => Language == "fr"; set { if (value) Language = "fr"; } }
        public bool IsEnglish { get => Language == "en"; set { if (value) Language = "en"; } }

        public bool MinimizeToTray
        {
            get => _state.MinimizeToTray;
            set { if (_state.MinimizeToTray != value) { _state.MinimizeToTray = value; Raise(); ScheduleSave(); } }
        }

        public double ReapplySeconds
        {
            get => _state.ReapplySeconds;
            set { int v = (int)Math.Round(value); if (_state.ReapplySeconds != v) { _state.ReapplySeconds = v; Raise(); ConfigureReapply(); ScheduleSave(); } }
        }

        public string? SelectedLut
        {
            get => Current.LutFile;
            set { if (_refreshingLuts) return; if (Current.LutFile != value) Current.LutFile = value; }
        }

        public string LutInfo
        {
            get
            {
                var f = Current.LutFile;
                if (string.IsNullOrEmpty(f)) return T.NoLutSelected;
                var l = _engine.Luts.Get(f);
                if (l == null) return T.LutMissing(f);
                return l.Is3D ? T.LutInfo3d(f, l.Size) : T.LutInfo1d(f, l.Size);
            }
        }

        // ------------------------------------------------------------ commandes
        public ICommand ToggleFiltersCommand { get; private set; } = null!;
        public ICommand ResetCurrentCommand { get; private set; } = null!;
        public ICommand RestoreOriginalCommand { get; private set; } = null!;
        public ICommand ResetLinearCommand { get; private set; } = null!;
        public ICommand CopyToAllCommand { get; private set; } = null!;
        public ICommand RefreshMonitorsCommand { get; private set; } = null!;
        public ICommand SaveProfileCommand { get; private set; } = null!;
        public ICommand UpdateProfileCommand { get; private set; } = null!;
        public ICommand RenameProfileCommand { get; private set; } = null!;
        public ICommand ApplyProfileCommand { get; private set; } = null!;
        public ICommand ApplyProfileToAllCommand { get; private set; } = null!;
        public ICommand DeleteProfileCommand { get; private set; } = null!;
        public ICommand ImportProfileCommand { get; private set; } = null!;
        public ICommand ExportProfileCommand { get; private set; } = null!;
        public ICommand RestoreFactoryProfilesCommand { get; private set; } = null!;
        public ICommand ImportLutCommand { get; private set; } = null!;
        public ICommand ExportBakedLutCommand { get; private set; } = null!;
        public ICommand ExportSelectedLutCommand { get; private set; } = null!;
        public ICommand ClearLutCommand { get; private set; } = null!;
        public ICommand DeleteLutCommand { get; private set; } = null!;
        public ICommand ResetGradeCommand { get; private set; } = null!;
        public ICommand ResetBasicCommand { get; private set; } = null!;
        public ICommand ResetColorCommand { get; private set; } = null!;
        public ICommand ResetTonesCommand { get; private set; } = null!;
        public ICommand LoadPreviewImageCommand { get; private set; } = null!;
        public ICommand UseTestPatternCommand { get; private set; } = null!;
        public ICommand ToggleCrosshairCommand { get; private set; } = null!;
        public ICommand ResetCrosshairCommand { get; private set; } = null!;
        public ICommand CentreCrosshairCommand { get; private set; } = null!;
        public ICommand ApplyCrosshairPresetCommand { get; private set; } = null!;
        public ICommand ApplyResolutionCommand { get; private set; } = null!;
        public ICommand OpenProfileCommand { get; private set; } = null!;

        void BuildCommands()
        {
            ToggleFiltersCommand = new RelayCommand(() => FiltersEnabled = !FiltersEnabled);
            ToggleCrosshairCommand = new RelayCommand(ToggleCrosshair);
            ResetCrosshairCommand = new RelayCommand(() => { Crosshair.Reset(); StatusText = T.StCrosshairReset; });
            ApplyCrosshairPresetCommand = new RelayCommand(p => ApplyCrosshairPreset(p as CrosshairPreset));
            ApplyResolutionCommand = new RelayCommand(ApplyResolution);
            OpenProfileCommand = new RelayCommand(OpenProfile);
            CentreCrosshairCommand = new RelayCommand(() => { Crosshair.OffsetX = 0; Crosshair.OffsetY = 0; StatusText = T.StCrosshairCentred; });
            ResetCurrentCommand = new RelayCommand(() => { Current.Reset(); StatusText = T.StDisplayReset; });
            ResetBasicCommand = new RelayCommand(() =>
            {
                Current.Brightness = 0; Current.Contrast = 0; Current.Gamma = 1; Current.Exposure = 0; Current.Saturation = 0;
                StatusText = T.StBasicReset;
            });
            ResetColorCommand = new RelayCommand(() =>
            {
                Current.Temperature = 0; Current.Tint = 0; Current.Red = 0; Current.Green = 0; Current.Blue = 0;
                StatusText = T.StColourReset;
            });
            ResetTonesCommand = new RelayCommand(() =>
            {
                Current.Shadows = 0; Current.Highlights = 0; Current.Clarity = 0; Current.Dehaze = 0;
                StatusText = T.StTonesReset;
            });
            LoadPreviewImageCommand = new RelayCommand(LoadPreviewImage);
            UseTestPatternCommand = new RelayCommand(() =>
            {
                if (_previewSource == null) return;
                _previewSource = null;
                BeforeImage = null; UpdatePreview();
                Raise(nameof(PreviewSourceNote));
                StatusText = T.StBackToPattern;
            }, () => _previewSource != null);
            ResetGradeCommand = new RelayCommand(() =>
            {
                Current.Lift.Reset(); Current.GradeGamma.Reset(); Current.Gain.Reset(); Current.Midtones = 0;
                StatusText = T.StGradeReset;
            });
            RestoreOriginalCommand = new RelayCommand(() =>
            {
                FiltersEnabled = false; _engine.RestoreOriginal(); UpdatePreview();
                StatusText = T.StRestoredOriginal;
            });
            ResetLinearCommand = new RelayCommand(() =>
            {
                FiltersEnabled = false; _engine.ResetLinear(); UpdatePreview();
                StatusText = T.StRestoredLinear;
            });
            CopyToAllCommand = new RelayCommand(() =>
            {
                foreach (var m in Monitors) if (m != _selected) m.Settings.CopyFrom(Current);
                StatusText = T.StCopiedToAll;
            }, () => _selected != null && Monitors.Count > 1);
            RefreshMonitorsCommand = new RelayCommand(DetectMonitors);

            SaveProfileCommand = new RelayCommand(() =>
            {
                var name = string.IsNullOrWhiteSpace(ProfileName) ? T.ProfileDefaultName(Profiles.Count + 1) : ProfileName.Trim();
                var p = new Profile { Name = name, Description = T.ProfileCreatedOn(DateTime.Now.ToString("dd/MM/yyyy HH:mm")), Settings = Current.Clone() };
                Profiles.Add(p); SelectedProfile = p; PersistProfiles();
                StatusText = T.StProfileCreated(name);
            });
            UpdateProfileCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null) return;
                SelectedProfile.Settings = Current.Clone(); PersistProfiles();
                StatusText = T.StProfileUpdated(SelectedProfile.Name);
            }, () => SelectedProfile != null);
            RenameProfileCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null || string.IsNullOrWhiteSpace(ProfileName)) return;
                SelectedProfile.Name = ProfileName.Trim(); PersistProfiles();
                StatusText = T.StProfileRenamed;
            }, () => SelectedProfile != null);
            ApplyProfileCommand = new RelayCommand(() => { if (SelectedProfile != null) ApplyProfile(SelectedProfile); }, () => SelectedProfile != null);
            ApplyProfileToAllCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null) return;
                foreach (var m in Monitors) m.Settings.CopyFrom(SelectedProfile.Settings);
                _state.ActiveProfileId = SelectedProfile.Id; ScheduleSave();
                StatusText = T.StProfileAppliedAll(SelectedProfile.Name);
            }, () => SelectedProfile != null);
            DeleteProfileCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null) return;
                if (MessageBox.Show(T.AskDeleteProfile(SelectedProfile.Name), T.DlgTitle, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                var idx = Profiles.IndexOf(SelectedProfile);
                Profiles.Remove(SelectedProfile);
                SelectedProfile = Profiles.Count > 0 ? Profiles[Math.Min(idx, Profiles.Count - 1)] : null;
                PersistProfiles(); StatusText = T.StProfileDeleted;
            }, () => SelectedProfile != null);
            ImportProfileCommand = new RelayCommand(ImportProfile);
            ExportProfileCommand = new RelayCommand(ExportProfile, () => SelectedProfile != null);
            RestoreFactoryProfilesCommand = new RelayCommand(() =>
            {
                int added = 0;
                foreach (var f in StorageService.FactoryProfiles())
                    if (!Profiles.Any(p => p.Name.Equals(f.Name, StringComparison.OrdinalIgnoreCase))) { Profiles.Add(f); added++; }
                PersistProfiles(); StatusText = added == 0 ? T.StFactoryAlready : T.StFactoryRestored(added);
            });

            ImportLutCommand = new RelayCommand(ImportLut);
            ExportBakedLutCommand = new RelayCommand(ExportBakedLut);
            ExportSelectedLutCommand = new RelayCommand(ExportSelectedLut, () => !string.IsNullOrEmpty(Current.LutFile));
            ClearLutCommand = new RelayCommand(() => { Current.LutFile = null; StatusText = T.StLutRemoved; }, () => !string.IsNullOrEmpty(Current.LutFile));
            DeleteLutCommand = new RelayCommand(() =>
            {
                var f = Current.LutFile; if (string.IsNullOrEmpty(f)) return;
                if (MessageBox.Show(T.AskDeleteLut(f), T.DlgTitle, MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                foreach (var m in Monitors) if (m.Settings.LutFile == f) m.Settings.LutFile = null;
                _engine.Luts.Delete(f); RefreshLutList(); StatusText = T.StLutDeleted;
            }, () => !string.IsNullOrEmpty(Current.LutFile));
        }

        // ------------------------------------------------------------ profil local
        void OnProfileChanged() => ScheduleSave();

        void ReloadAvatar() => AvatarImage = AvatarService.Load();

        void OpenProfile()
        {
            try
            {
                var w = new Views.ProfileWindow(this);
                if (_window != null && _window.IsVisible) w.Owner = _window;
                w.ShowDialog();
            }
            catch { /* la fenêtre de profil ne doit jamais faire tomber l'application */ }
        }

        /// <summary>Demande une image, la recadre au carré et l'enregistre comme photo de profil.</summary>
        public void PickAvatar()
        {
            var dlg = new OpenFileDialog { Filter = T.ProfFilter, Multiselect = false };
            if (dlg.ShowDialog() != true) return;

            if (!AvatarService.SaveFrom(dlg.FileName)) { StatusText = T.StProfPhotoFailed; return; }

            Profile.AvatarVersion++;   // force le réaffichage : le chemin du fichier ne change pas
            ReloadAvatar();
            StatusText = T.StProfSaved;
        }

        public void RemoveAvatar()
        {
            AvatarService.Remove();
            Profile.AvatarVersion++;
            ReloadAvatar();
            StatusText = T.StProfSaved;
        }

        // ------------------------------------------------------------ résolution d'écran
        /// <summary>Relit tous les modes du pilote pour l'écran sélectionné.</summary>
        void RebuildModes()
        {
            _loadingModes = true;
            try
            {
                Resolutions.Clear();
                Rates.Clear();
                _modes = new List<DisplayMode>();

                var mon = _selected;
                DisplayMode? cur = null;
                if (mon != null && !string.IsNullOrEmpty(mon.DeviceName))
                {
                    _modes = DisplayModeService.Enumerate(mon.DeviceName);
                    cur = DisplayModeService.Current(mon.DeviceName);
                }

                var seen = new HashSet<long>();
                foreach (var m in _modes)
                {
                    long key = ((long)m.Width << 20) | (uint)m.Height;
                    if (!seen.Add(key)) continue;
                    Resolutions.Add(new ResolutionItem
                    {
                        Width = m.Width,
                        Height = m.Height,
                        Label = $"{m.Width} × {m.Height}"
                    });
                }

                _resolution = null;
                if (cur.HasValue)
                    foreach (var r in Resolutions)
                        if (r.Width == cur.Value.Width && r.Height == cur.Value.Height) { _resolution = r; break; }
                if (_resolution == null && Resolutions.Count > 0) _resolution = Resolutions[0];
                Raise(nameof(SelectedResolution));

                RebuildRates(cur?.Hz);
                ResCurrentLine = cur.HasValue
                    ? T.ResCurrentLine(cur.Value.Width, cur.Value.Height, cur.Value.Hz)
                    : T.ResNone;
            }
            catch
            {
                ResCurrentLine = T.ResNone;
            }
            finally { _loadingModes = false; }
        }

        /// <summary>Remplit les fréquences de la définition choisie, la plus élevée en premier.</summary>
        void RebuildRates(int? prefer)
        {
            Rates.Clear();
            var r = _resolution;
            if (r != null)
            {
                var hz = new List<int>();
                foreach (var m in _modes)
                    if (m.Width == r.Width && m.Height == r.Height && !hz.Contains(m.Hz)) hz.Add(m.Hz);
                hz.Sort((a, b) => b.CompareTo(a));
                foreach (var v in hz) Rates.Add(new RateItem { Hz = v, Label = $"{v} Hz" });
            }

            _rate = null;
            if (prefer.HasValue)
                foreach (var x in Rates)
                    if (x.Hz == prefer.Value) { _rate = x; break; }
            if (_rate == null && Rates.Count > 0) _rate = Rates[0];
            Raise(nameof(SelectedRate));
        }

        /// <summary>
        /// Applique la définition et la fréquence choisies. Le mode est d'abord testé, puis
        /// un compte à rebours revient en arrière si l'utilisateur ne confirme pas.
        /// </summary>
        void ApplyResolution()
        {
            var mon = _selected;
            var r = _resolution;
            var hz = _rate;
            if (mon == null || r == null || hz == null || string.IsNullOrEmpty(mon.DeviceName)) return;

            var before = DisplayModeService.Current(mon.DeviceName);
            var target = new DisplayMode(r.Width, r.Height, hz.Hz, 32, false);

            if (before.HasValue && before.Value.Equals(target)) { StatusText = T.StResUnchanged; return; }

            int test = DisplayModeService.Test(mon.DeviceName, target);
            if (test != Native.NativeMethods.DISP_CHANGE_SUCCESSFUL)
            { StatusText = T.StResRefused(DescribeModeError(test)); return; }

            int applied = DisplayModeService.Apply(mon.DeviceName, target);
            if (applied != Native.NativeMethods.DISP_CHANGE_SUCCESSFUL)
            { StatusText = T.StResRefused(DescribeModeError(applied)); return; }

            bool keep = Views.ConfirmModeWindow.Ask(_window, target.ToString(), 15);
            if (!keep && before.HasValue) DisplayModeService.Apply(mon.DeviceName, before.Value);

            DetectMonitors();   // réapplique les filtres et replace le viseur
            RebuildModes();
            StatusText = keep ? T.StResApplied(target.ToString(), mon.Name) : T.StResReverted;
        }

        string DescribeModeError(int code) => code switch
        {
            Native.NativeMethods.DISP_CHANGE_RESTART => T.ResErrRestart,
            Native.NativeMethods.DISP_CHANGE_BADMODE => T.ResErrBadMode,
            Native.NativeMethods.DISP_CHANGE_FAILED => T.ResErrFailed,
            _ => T.ResErrOther,
        };

        // ------------------------------------------------------------ viseur superposé
        /// <summary>Écrans sur lesquels le viseur doit apparaître, selon le réglage choisi.</summary>
        List<ScreenRect> CrosshairTargets()
        {
            var chosen = new List<MonitorInfo>();
            if (Monitors.Count > 0)
            {
                if (Crosshair.Target == CrosshairTarget.All) chosen.AddRange(Monitors);
                else if (Crosshair.Target == CrosshairTarget.Selected)
                    chosen.Add(_selected ?? Monitors.FirstOrDefault(x => x.IsPrimary) ?? Monitors[0]);
                else
                    chosen.Add(Monitors.FirstOrDefault(x => x.IsPrimary) ?? Monitors[0]);
            }
            var list = new List<ScreenRect>();
            foreach (var m in chosen)
                if (m.Width > 0 && m.Height > 0) list.Add(new ScreenRect(m.X, m.Y, m.Width, m.Height));
            return list;
        }

        /// <summary>Les dix viseurs tout prêts proposés dans la page Viseur.</summary>
        void BuildCrosshairPresets()
        {
            CrosshairPresets.Clear();
            void Add(string name, string sub, CrosshairShape shape, double size, double th,
                     double gap, string colour, bool outline, double dot = 3)
                => CrosshairPresets.Add(new CrosshairPreset
                {
                    Name = name, Subtitle = sub, Shape = shape, Size = size, Thickness = th,
                    Gap = gap, DotSize = dot, Colour = colour, Outline = outline
                });

            Add(T.PreClassic,     T.PreClassicSub,     CrosshairShape.Cross,    12, 3, 0, "#FFFFFF", false);
            Add(T.PreMinimal,     T.PreMinimalSub,     CrosshairShape.Cross,     9, 2, 4, "#FFFFFF", false);
            Add(T.PreTurquoise,   T.PreTurquoiseSub,   CrosshairShape.Cross,    11, 4, 3, "#22D3EE", false);
            Add(T.PreGreen,       T.PreGreenSub,       CrosshairShape.Cross,    11, 4, 3, "#2EE62E", false);
            Add(T.PreRed,         T.PreRedSub,         CrosshairShape.Cross,    11, 4, 3, "#FF2D20", false);
            Add(T.PrePurple,      T.PrePurpleSub,      CrosshairShape.Cross,    11, 4, 4, "#C026D3", false);
            Add(T.PreOutlined,    T.PreOutlinedSub,    CrosshairShape.HollowDot, 10, 7, 0, "#FFFFFF", true, 3);
            Add(T.PreThick,       T.PreThickSub,       CrosshairShape.Cross,    10, 5, 5, "#FFFFFF", false);
            Add(T.PreBigOutline,  T.PreBigOutlineSub,  CrosshairShape.HollowDot, 16, 9, 0, "#FFFFFF", true, 4);
            Add(T.PreYellow,      T.PreYellowSub,      CrosshairShape.Cross,    11, 4, 3, "#F5E70B", false);
        }

        void ApplyCrosshairPreset(CrosshairPreset? p)
        {
            if (p == null) return;
            p.ApplyTo(Crosshair);
            StatusText = T.StCrosshairPreset(p.Name);
        }

        void ToggleCrosshair()
        {
            Crosshair.Enabled = !Crosshair.Enabled;
            StatusText = Crosshair.Enabled ? T.StCrosshairOn : T.StCrosshairOff;
        }

        /// <summary>Un réglage du viseur a bougé : on remet les fenêtres en accord et on enregistre.</summary>
        void OnCrosshairChanged()
        {
            _crosshair?.Refresh();
            ScheduleSave();
        }

        // ------------------------------------------------------------ écrans
        void DetectMonitors()
        {
            var prevKey = _selected?.Key ?? _state.SelectedMonitorKey;
            var found = _engine.Detect(_state.Monitors);
            _engine.Monitors.Clear();
            foreach (var m in found)
            {
                var mm = m;
                mm.Settings.Changed += () => OnSettingsChanged(mm);
                mm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(MonitorInfo.Enabled)) OnSettingsChanged(mm); };
                _engine.Monitors.Add(mm);
            }
            SelectedMonitor = Monitors.FirstOrDefault(x => x.Key == prevKey)
                ?? Monitors.FirstOrDefault(x => x.Name.Contains("274CXF", StringComparison.OrdinalIgnoreCase))
                ?? Monitors.FirstOrDefault(x => x.IsPrimary) ?? Monitors.FirstOrDefault();
            _engine.ApplyAll();
            UpdatePreview();
            _crosshair?.Refresh();   // résolution ou disposition des écrans modifiée
            RebuildModes();
            StatusText = T.StDisplaysDetected(Monitors.Count);
        }

        void OnDisplaySettingsChanged(object? s, EventArgs e)
            => Application.Current?.Dispatcher.BeginInvoke(new Action(() => { DetectMonitors(); StatusText = T.StDisplaysChanged; }));

        // ------------------------------------------------------------ application des réglages
        void OnSettingsChanged(MonitorInfo m)
        {
            _pending.Add(m);
            _applyTimer.Stop(); _applyTimer.Start();
        }

        void FlushPending()
        {
            _applyTimer.Stop();
            var list = _pending.ToList(); _pending.Clear();
            foreach (var m in list) _engine.Apply(m);
            if (_selected != null && list.Contains(_selected)) { UpdatePreview(); Raise(nameof(LutInfo)); Raise(nameof(SelectedLut)); }
            StatusText = _selected?.Status ?? StatusText;
            ScheduleSave();
        }

        void ApplyProfile(Profile p)
        {
            if (_selected == null) { StatusText = T.NoDisplaySelected; return; }
            _selected.Settings.CopyFrom(p.Settings);
            _state.ActiveProfileId = p.Id; ScheduleSave();
            StatusText = T.StProfileApplied(p.Name, _selected.Name);
        }

        void CycleProfile()
        {
            if (Profiles.Count == 0) return;
            int i = Profiles.ToList().FindIndex(p => p.Id == _state.ActiveProfileId);
            var next = Profiles[(i + 1) % Profiles.Count];
            SelectedProfile = next; ApplyProfile(next);
        }

        /// <summary>
        /// La réapplication périodique de la rampe ne sert à rien quand les filtres sont coupés :
        /// dans ce cas le minuteur est arrêté, l'application ne fait plus rien du tout.
        /// </summary>
        void ConfigureReapply()
        {
            _reapplyTimer.Stop();
            if (_state.ReapplySeconds > 0 && _engine.FiltersEnabled)
            {
                _reapplyTimer.Interval = TimeSpan.FromSeconds(_state.ReapplySeconds);
                _reapplyTimer.Start();
            }
        }

        void UpdatePreview()
        {
            // Fenêtre fermée dans la zone de notification ou réduite : aucun calcul d'aperçu.
            // C'est le poste de dépense le plus lourd (deux images recalculées pixel par pixel).
            if (_window != null && !UiVisible) { _previewDirty = true; return; }
            _previewDirty = false;
            BeforeImage ??= PreviewRenderer.Render(null, false, _previewSource);
            if (_selected == null) { AfterImage = BeforeImage; return; }
            var pipe = new ColorPipeline(_selected.Settings, _engine.Luts.Get(_selected.Settings.LutFile));
            AfterImage = FiltersEnabled && _selected.Enabled ? PreviewRenderer.Render(pipe, ShowIdeal, _previewSource) : BeforeImage;
        }

        /// <summary>Charge une image de l'utilisateur et recalcule l'aperçu dessus.</summary>
        void LoadPreviewImage()
        {
            var dlg = new OpenFileDialog
            {
                Filter = T.FilterImages
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                _previewSource = PreviewRenderer.Load(dlg.FileName);
                BeforeImage = null; UpdatePreview();
                Raise(nameof(PreviewSourceNote));
                StatusText = T.StPreviewImage(_previewSource.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(T.DlgUnreadableImage + "\n" + ex.Message, T.DlgTitle, MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        /// <summary>
        /// Remplace une seule fois les anciens profils d'usine par les nouveaux,
        /// sans toucher aux profils créés par l'utilisateur.
        /// </summary>
        void MigrateProfilesIfNeeded()
        {
            if (_state.ProfilesVersion >= StorageService.FactoryVersion) return;
            var mine = Profiles.Where(p => !StorageService.LegacyFactoryNames
                             .Any(n => n.Equals(p.Name, StringComparison.OrdinalIgnoreCase))).ToList();
            Profiles.Clear();
            foreach (var f in StorageService.FactoryProfiles()) Profiles.Add(f);
            foreach (var p in mine)
                if (!Profiles.Any(x => x.Name.Equals(p.Name, StringComparison.OrdinalIgnoreCase))) Profiles.Add(p);
            _state.ProfilesVersion = StorageService.FactoryVersion;
            _store.SaveProfiles(Profiles);
            _store.SaveState(_state);
        }

        // ------------------------------------------------------------ profils : fichiers
        void PersistProfiles() => _store.SaveProfiles(Profiles);

        void ImportProfile()
        {
            var dlg = new OpenFileDialog { Filter = T.FilterProfileOpen, Multiselect = true };
            if (dlg.ShowDialog() != true) return;
            int ok = 0;
            foreach (var f in dlg.FileNames)
            {
                try { var p = StorageService.ImportProfile(f, _engine.Luts); Profiles.Add(p); SelectedProfile = p; ok++; }
                catch (Exception ex) { MessageBox.Show(T.DlgImportFailedFile(Path.GetFileName(f), ex.Message), T.DlgTitle, MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
            RefreshLutList(); PersistProfiles();
            StatusText = T.StProfilesImported(ok);
        }

        void ExportProfile()
        {
            if (SelectedProfile == null) return;
            var dlg = new SaveFileDialog { Filter = T.FilterProfileSave, FileName = SelectedProfile.Name + ".tcprofile" };
            if (dlg.ShowDialog() != true) return;
            try { StorageService.ExportProfile(SelectedProfile, dlg.FileName, _engine.Luts); StatusText = T.StProfileExported; }
            catch (Exception ex) { MessageBox.Show(ex.Message, T.DlgExportFailed, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // ------------------------------------------------------------ LUT
        void RefreshLutList()
        {
            _refreshingLuts = true;
            try { LutNames.Clear(); foreach (var n in _engine.Luts.List()) LutNames.Add(n); }
            finally { _refreshingLuts = false; }
            Raise(nameof(SelectedLut)); Raise(nameof(LutInfo));
        }

        void ImportLut()
        {
            var dlg = new OpenFileDialog { Filter = "LUT .cube (*.cube)|*.cube", Multiselect = true };
            if (dlg.ShowDialog() != true) return;
            string? last = null;
            foreach (var f in dlg.FileNames)
            {
                try { last = _engine.Luts.Import(f); }
                catch (Exception ex) { MessageBox.Show(T.DlgInvalidLut(Path.GetFileName(f), ex.Message), T.DlgImportFailed, MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
            RefreshLutList();
            if (last != null) { Current.LutFile = last; StatusText = T.StLutImported(last); }
        }

        void ExportBakedLut()
        {
            var dlg = new SaveFileDialog { Filter = "LUT .cube (*.cube)|*.cube", FileName = "ColorVision-" + (_selected?.Name ?? "ecran").Replace(' ', '-') + ".cube" };
            if (dlg.ShowDialog() != true) return;
            try
            {
                var pipe = new ColorPipeline(Current, _engine.Luts.Get(Current.LutFile));
                pipe.BakeToLut(33, T.LutExportTitle).Save(dlg.FileName);
                StatusText = T.StLutBaked;
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, T.DlgExportFailed, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        void ExportSelectedLut()
        {
            var f = Current.LutFile; if (string.IsNullOrEmpty(f)) return;
            var dlg = new SaveFileDialog { Filter = "LUT .cube (*.cube)|*.cube", FileName = f };
            if (dlg.ShowDialog() != true) return;
            try { File.Copy(_engine.Luts.PathOf(f), dlg.FileName, true); StatusText = T.StLutCopied; }
            catch (Exception ex) { MessageBox.Show(ex.Message, T.DlgExportFailed, MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // ------------------------------------------------------------ raccourcis
        public void AttachWindow(Window w)
        {
            _window = w;
            w.IsVisibleChanged += (_, _) => OnUiVisibilityChanged();
            w.StateChanged += (_, _) => OnUiVisibilityChanged();
            _hotkeys = new HotkeyService(w);
            RegisterHotkeys();

            _crosshair = new CrosshairService(_state.Crosshair, CrosshairTargets);
            _crosshair.Refresh();
        }

        /// <summary>Vrai seulement quand la fenêtre est réellement affichée à l'écran.</summary>
        bool UiVisible => _window != null && _window.IsVisible && _window.WindowState != WindowState.Minimized;

        /// <summary>En revenant à l'écran, on rattrape l'aperçu laissé de côté pendant l'absence.</summary>
        void OnUiVisibilityChanged()
        {
            if (UiVisible && _previewDirty) UpdatePreview();
        }

        void RegisterHotkeys()
        {
            if (_hotkeys == null) return;
            var failed = new List<string>();
            if (!_hotkeys.Register(1, _state.ToggleHotkey, () => FiltersEnabled = !FiltersEnabled)) failed.Add(T.HkToggleShort);
            if (!_hotkeys.Register(2, _state.NextProfileHotkey, CycleProfile)) failed.Add(T.HkNextShort);
            if (!_hotkeys.Register(3, _state.OpenHotkey, () => OpenRequested?.Invoke())) failed.Add(T.HkOpenShort);
            if (!_hotkeys.Register(4, _state.CrosshairHotkey, ToggleCrosshair)) failed.Add(T.ChHotkeyShort);
            if (failed.Count > 0) StatusText = T.HkUnavailable + string.Join(", ", failed);
        }

        /// <summary>which : 1 = activer/désactiver, 2 = profil suivant, 3 = ouvrir, 4 = viseur.</summary>
        public void SetHotkey(int which, HotkeyBinding b)
        {
            var target = which == 1 ? _state.ToggleHotkey
                       : which == 2 ? _state.NextProfileHotkey
                       : which == 4 ? _state.CrosshairHotkey
                       : _state.OpenHotkey;
            target.Ctrl = b.Ctrl; target.Alt = b.Alt; target.Shift = b.Shift; target.Win = b.Win; target.Key = b.Key;
            RegisterHotkeys(); ScheduleSave();
            if (!StatusText.StartsWith(T.HkUnavailablePrefix)) StatusText = T.HkSaved + target.Display;
        }

        // ------------------------------------------------------------ sauvegarde
        void ScheduleSave() { _saveTimer.Stop(); _saveTimer.Start(); }

        void SaveAll()
        {
            foreach (var m in Monitors) _state.Monitors[m.Key] = new MonitorState { Settings = m.Settings.Clone(), Enabled = m.Enabled };
            _store.SaveState(_state);
            PersistProfiles();
        }

        public void Dispose()
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _applyTimer.Stop(); _reapplyTimer.Stop(); _saveTimer.Stop();
            SaveAll();
            _state.Crosshair.Changed -= OnCrosshairChanged;
            _state.Profile.Changed -= OnProfileChanged;
            _crosshair?.Dispose();   // ferme les fenêtres de viseur
            _hotkeys?.Dispose();
            _engine.Dispose(); // restaure les rampes d'origine et la saturation neutre
        }
    }
}
