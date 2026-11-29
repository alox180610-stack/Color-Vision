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
        Window? _window;
        bool _previewDirty;
        MonitorInfo? _selected;
        Profile? _selectedProfile;
        string _status = "Prêt", _profileName = "";
        bool _showIdeal, _refreshingLuts;
        BitmapSource? _before, _after;
        PreviewRenderer.SourceImage? _previewSource;

        public event Action? OpenRequested;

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

        public MonitorInfo? SelectedMonitor
        {
            get => _selected;
            set
            {
                if (!Set(ref _selected, value)) return;
                Raise(nameof(Current)); Raise(nameof(SelectedLut)); Raise(nameof(LutInfo)); Raise(nameof(SelectedMonitorTitle));
                UpdatePreview();
                if (value != null) { _state.SelectedMonitorKey = value.Key; ScheduleSave(); }
            }
        }

        /// <summary>Réglages de l'écran sélectionné (jamais null pour que les liaisons restent valides).</summary>
        public ColorSettings Current => _selected?.Settings ?? _fallback;
        public string SelectedMonitorTitle => _selected == null ? "Aucun écran" : _selected.Title;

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
            ? "Mire de test intégrée, calculée par l'application. Ce n'est pas une capture en direct de votre écran ni d'un jeu."
            : $"Votre image : {_previewSource.FileName}. Les mêmes calculs qu'à l'écran lui sont appliqués ; ce n'est pas une capture en direct.";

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
                StatusText = value ? "Filtres activés" : "Filtres désactivés";
                ScheduleSave();
            }
        }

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
                if (string.IsNullOrEmpty(f)) return "Aucune LUT sélectionnée.";
                var l = _engine.Luts.Get(f);
                if (l == null) return $"{f} : fichier absent ou illisible.";
                return l.Is3D
                    ? $"{f} · 3D {l.Size}³ · appliquée à l'écran par projection sur l'axe gris. Les interactions entre couleurs de la LUT ne sont pas rendues ; l'aperçu « idéal » et l'export les conservent."
                    : $"{f} · 1D {l.Size} points · appliquée fidèlement canal par canal.";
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

        void BuildCommands()
        {
            ToggleFiltersCommand = new RelayCommand(() => FiltersEnabled = !FiltersEnabled);
            ResetCurrentCommand = new RelayCommand(() => { Current.Reset(); StatusText = "Réglages de l'écran remis à zéro"; });
            ResetBasicCommand = new RelayCommand(() =>
            {
                Current.Brightness = 0; Current.Contrast = 0; Current.Gamma = 1; Current.Exposure = 0; Current.Saturation = 0;
                StatusText = "Section Basique remise à zéro";
            });
            ResetColorCommand = new RelayCommand(() =>
            {
                Current.Temperature = 0; Current.Tint = 0; Current.Red = 0; Current.Green = 0; Current.Blue = 0;
                StatusText = "Section Couleur remise à zéro";
            });
            ResetTonesCommand = new RelayCommand(() =>
            {
                Current.Shadows = 0; Current.Highlights = 0; Current.Clarity = 0; Current.Dehaze = 0;
                StatusText = "Section Tons remise à zéro";
            });
            LoadPreviewImageCommand = new RelayCommand(LoadPreviewImage);
            UseTestPatternCommand = new RelayCommand(() =>
            {
                if (_previewSource == null) return;
                _previewSource = null;
                BeforeImage = null; UpdatePreview();
                Raise(nameof(PreviewSourceNote));
                StatusText = "Aperçu : retour à la mire de test intégrée";
            }, () => _previewSource != null);
            ResetGradeCommand = new RelayCommand(() =>
            {
                Current.Lift.Reset(); Current.GradeGamma.Reset(); Current.Gain.Reset(); Current.Midtones = 0;
                StatusText = "Lift / Gamma / Gain remis à zéro";
            });
            RestoreOriginalCommand = new RelayCommand(() =>
            {
                FiltersEnabled = false; _engine.RestoreOriginal(); UpdatePreview();
                StatusText = "Rampes d'origine restaurées, saturation neutralisée, filtres désactivés";
            });
            ResetLinearCommand = new RelayCommand(() =>
            {
                FiltersEnabled = false; _engine.ResetLinear(); UpdatePreview();
                StatusText = "Rampes linéaires Windows rétablies (si vous utilisez un calibrage ICC, relancez son chargeur)";
            });
            CopyToAllCommand = new RelayCommand(() =>
            {
                foreach (var m in Monitors) if (m != _selected) m.Settings.CopyFrom(Current);
                StatusText = "Réglages copiés vers tous les écrans";
            }, () => _selected != null && Monitors.Count > 1);
            RefreshMonitorsCommand = new RelayCommand(DetectMonitors);

            SaveProfileCommand = new RelayCommand(() =>
            {
                var name = string.IsNullOrWhiteSpace(ProfileName) ? $"Profil {Profiles.Count + 1}" : ProfileName.Trim();
                var p = new Profile { Name = name, Description = $"Créé le {DateTime.Now:dd/MM/yyyy HH:mm}", Settings = Current.Clone() };
                Profiles.Add(p); SelectedProfile = p; PersistProfiles();
                StatusText = $"Profil « {name} » créé à partir de l'écran actuel";
            });
            UpdateProfileCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null) return;
                SelectedProfile.Settings = Current.Clone(); PersistProfiles();
                StatusText = $"Profil « {SelectedProfile.Name} » mis à jour avec les réglages actuels";
            }, () => SelectedProfile != null);
            RenameProfileCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null || string.IsNullOrWhiteSpace(ProfileName)) return;
                SelectedProfile.Name = ProfileName.Trim(); PersistProfiles();
                StatusText = "Profil renommé";
            }, () => SelectedProfile != null);
            ApplyProfileCommand = new RelayCommand(() => { if (SelectedProfile != null) ApplyProfile(SelectedProfile); }, () => SelectedProfile != null);
            ApplyProfileToAllCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null) return;
                foreach (var m in Monitors) m.Settings.CopyFrom(SelectedProfile.Settings);
                _state.ActiveProfileId = SelectedProfile.Id; ScheduleSave();
                StatusText = $"Profil « {SelectedProfile.Name} » appliqué à tous les écrans";
            }, () => SelectedProfile != null);
            DeleteProfileCommand = new RelayCommand(() =>
            {
                if (SelectedProfile == null) return;
                if (MessageBox.Show($"Supprimer le profil « {SelectedProfile.Name} » ?", "Color Vision", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                var idx = Profiles.IndexOf(SelectedProfile);
                Profiles.Remove(SelectedProfile);
                SelectedProfile = Profiles.Count > 0 ? Profiles[Math.Min(idx, Profiles.Count - 1)] : null;
                PersistProfiles(); StatusText = "Profil supprimé";
            }, () => SelectedProfile != null);
            ImportProfileCommand = new RelayCommand(ImportProfile);
            ExportProfileCommand = new RelayCommand(ExportProfile, () => SelectedProfile != null);
            RestoreFactoryProfilesCommand = new RelayCommand(() =>
            {
                int added = 0;
                foreach (var f in StorageService.FactoryProfiles())
                    if (!Profiles.Any(p => p.Name.Equals(f.Name, StringComparison.OrdinalIgnoreCase))) { Profiles.Add(f); added++; }
                PersistProfiles(); StatusText = added == 0 ? "Les profils d'usine sont déjà présents" : $"{added} profil(s) d'usine restauré(s)";
            });

            ImportLutCommand = new RelayCommand(ImportLut);
            ExportBakedLutCommand = new RelayCommand(ExportBakedLut);
            ExportSelectedLutCommand = new RelayCommand(ExportSelectedLut, () => !string.IsNullOrEmpty(Current.LutFile));
            ClearLutCommand = new RelayCommand(() => { Current.LutFile = null; StatusText = "LUT retirée de cet écran"; }, () => !string.IsNullOrEmpty(Current.LutFile));
            DeleteLutCommand = new RelayCommand(() =>
            {
                var f = Current.LutFile; if (string.IsNullOrEmpty(f)) return;
                if (MessageBox.Show($"Supprimer « {f} » de la bibliothèque ?", "Color Vision", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                foreach (var m in Monitors) if (m.Settings.LutFile == f) m.Settings.LutFile = null;
                _engine.Luts.Delete(f); RefreshLutList(); StatusText = "LUT supprimée";
            }, () => !string.IsNullOrEmpty(Current.LutFile));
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
            StatusText = $"{Monitors.Count} écran(s) détecté(s)";
        }

        void OnDisplaySettingsChanged(object? s, EventArgs e)
            => Application.Current?.Dispatcher.BeginInvoke(new Action(() => { DetectMonitors(); StatusText = "Configuration d'écrans modifiée : détection relancée"; }));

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
            if (_selected == null) { StatusText = "Aucun écran sélectionné"; return; }
            _selected.Settings.CopyFrom(p.Settings);
            _state.ActiveProfileId = p.Id; ScheduleSave();
            StatusText = $"Profil « {p.Name} » appliqué à {_selected.Name}";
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
                Filter = "Images (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|Tous les fichiers (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                _previewSource = PreviewRenderer.Load(dlg.FileName);
                BeforeImage = null; UpdatePreview();
                Raise(nameof(PreviewSourceNote));
                StatusText = $"Aperçu calculé sur votre image : {_previewSource.FileName}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Image illisible :\n" + ex.Message, "Color Vision", MessageBoxButton.OK, MessageBoxImage.Warning);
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
            var dlg = new OpenFileDialog { Filter = "Profil Color Vision (*.tcprofile;*.json)|*.tcprofile;*.json", Multiselect = true };
            if (dlg.ShowDialog() != true) return;
            int ok = 0;
            foreach (var f in dlg.FileNames)
            {
                try { var p = StorageService.ImportProfile(f, _engine.Luts); Profiles.Add(p); SelectedProfile = p; ok++; }
                catch (Exception ex) { MessageBox.Show($"Import impossible : {Path.GetFileName(f)}\n{ex.Message}", "Color Vision", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
            RefreshLutList(); PersistProfiles();
            StatusText = $"{ok} profil(s) importé(s)";
        }

        void ExportProfile()
        {
            if (SelectedProfile == null) return;
            var dlg = new SaveFileDialog { Filter = "Profil Color Vision (*.tcprofile)|*.tcprofile", FileName = SelectedProfile.Name + ".tcprofile" };
            if (dlg.ShowDialog() != true) return;
            try { StorageService.ExportProfile(SelectedProfile, dlg.FileName, _engine.Luts); StatusText = "Profil exporté (LUT incluse si présente)"; }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Export impossible", MessageBoxButton.OK, MessageBoxImage.Warning); }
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
                catch (Exception ex) { MessageBox.Show($"LUT invalide : {Path.GetFileName(f)}\n{ex.Message}", "Import impossible", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
            RefreshLutList();
            if (last != null) { Current.LutFile = last; StatusText = $"LUT importée et sélectionnée : {last}"; }
        }

        void ExportBakedLut()
        {
            var dlg = new SaveFileDialog { Filter = "LUT .cube (*.cube)|*.cube", FileName = "ColorVision-" + (_selected?.Name ?? "ecran").Replace(' ', '-') + ".cube" };
            if (dlg.ShowDialog() != true) return;
            try
            {
                var pipe = new ColorPipeline(Current, _engine.Luts.Get(Current.LutFile));
                pipe.BakeToLut(33, "Color Vision export").Save(dlg.FileName);
                StatusText = "LUT 3D 33³ exportée : tous les réglages actuels (et la LUT importée) y sont intégrés";
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Export impossible", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        void ExportSelectedLut()
        {
            var f = Current.LutFile; if (string.IsNullOrEmpty(f)) return;
            var dlg = new SaveFileDialog { Filter = "LUT .cube (*.cube)|*.cube", FileName = f };
            if (dlg.ShowDialog() != true) return;
            try { File.Copy(_engine.Luts.PathOf(f), dlg.FileName, true); StatusText = "LUT exportée (copie du fichier original)"; }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Export impossible", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // ------------------------------------------------------------ raccourcis
        public void AttachWindow(Window w)
        {
            _window = w;
            w.IsVisibleChanged += (_, _) => OnUiVisibilityChanged();
            w.StateChanged += (_, _) => OnUiVisibilityChanged();
            _hotkeys = new HotkeyService(w);
            RegisterHotkeys();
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
            if (!_hotkeys.Register(1, _state.ToggleHotkey, () => FiltersEnabled = !FiltersEnabled)) failed.Add("activer/désactiver");
            if (!_hotkeys.Register(2, _state.NextProfileHotkey, CycleProfile)) failed.Add("profil suivant");
            if (!_hotkeys.Register(3, _state.OpenHotkey, () => OpenRequested?.Invoke())) failed.Add("ouvrir l'application");
            if (failed.Count > 0) StatusText = "Raccourci indisponible (déjà pris par une autre application ?) : " + string.Join(", ", failed);
        }

        /// <summary>which : 1 = activer/désactiver, 2 = profil suivant, 3 = ouvrir.</summary>
        public void SetHotkey(int which, HotkeyBinding b)
        {
            var target = which == 1 ? _state.ToggleHotkey : which == 2 ? _state.NextProfileHotkey : _state.OpenHotkey;
            target.Ctrl = b.Ctrl; target.Alt = b.Alt; target.Shift = b.Shift; target.Win = b.Win; target.Key = b.Key;
            RegisterHotkeys(); ScheduleSave();
            if (!StatusText.StartsWith("Raccourci indisponible")) StatusText = "Raccourci enregistré : " + target.Display;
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
            _hotkeys?.Dispose();
            _engine.Dispose(); // restaure les rampes d'origine et la saturation neutre
        }
    }
}
