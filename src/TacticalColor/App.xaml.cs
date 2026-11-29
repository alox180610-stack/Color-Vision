using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using TacticalColor.Services;
using TacticalColor.ViewModels;
using TacticalColor.Views;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace TacticalColor
{
    public partial class App : Application
    {
        Mutex? _mutex;
        MainViewModel? _vm;
        Views.MainWindow? _win;
        Views.SplashWindow? _splash;
        Forms.NotifyIcon? _tray;
        bool _cleaned, _askLanguage;
        public static bool Quitting { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            _mutex = new Mutex(true, "ColorVision.SingleInstance", out bool created);
            if (!created)
            {
                MessageBox.Show(Services.Loc.I.DlgAlreadyRunning, Services.Loc.I.DlgTitle);
                Shutdown();
                return;
            }
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            AppPaths.Ensure();

            // la langue doit être connue avant de construire quoi que ce soit
            var saved = new StorageService().LoadState();
            _askLanguage = string.IsNullOrEmpty(saved.Language);
            Services.Loc.I.Lang = saved.Language ?? "fr";

            bool unclean = File.Exists(AppPaths.DirtyFlag);
            File.WriteAllText(AppPaths.DirtyFlag, DateTime.Now.ToString("o"));

            DispatcherUnhandledException += (_, ex) =>
            {
                try { File.AppendAllText(Path.Combine(AppPaths.Root, "crash.log"), $"{DateTime.Now:o}\n{ex.Exception}\n\n"); } catch { }
                try { _splash?.Close(); } catch { }
                Cleanup();
                MessageBox.Show(Services.Loc.I.DlgUnexpected + "\n\n" + ex.Exception.Message, Services.Loc.I.DlgTitle, MessageBoxButton.OK, MessageBoxImage.Error);
                ex.Handled = true;
                Shutdown(1);
            };
            SessionEnding += (_, _) => Cleanup();

            base.OnStartup(e);

            // Lancement en arrière-plan : ni écran de chargement, ni son.
            if (e.Args.Contains("--minimized")) { FinishStartup(e, unclean); return; }

            _splash = new Views.SplashWindow();
            _splash.Show();

            // Laisse l'écran de chargement s'afficher, puis construit l'application.
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            timer.Tick += (_, _) => { timer.Stop(); FinishStartup(e, unclean); };
            timer.Start();
        }

        void FinishStartup(StartupEventArgs e, bool unclean)
        {
            try { _splash?.Close(); } catch { }
            _splash = null;

            // premier lancement : on demande la langue une seule fois, avant de créer
            // les profils d'usine, pour qu'ils portent le bon nom
            string? chosen = null;
            if (_askLanguage)
            {
                var ask = new Views.LanguageWindow();
                ask.ShowDialog();
                chosen = ask.Chosen;
                Services.Loc.I.Lang = chosen;
            }

            _vm = new MainViewModel(unclean);
            if (chosen != null) _vm.Language = chosen;
            _win = new Views.MainWindow(_vm);
            MainWindow = _win;
            _vm.AttachWindow(_win);
            _vm.OpenRequested += ShowMain;
            CreateTray();

            if (!e.Args.Contains("--minimized"))
            {
                _win.Show();
                if (_vm.StartupSound) StartupChime.Play();
            }
            if (unclean) _vm.StatusText = Services.Loc.I.StUnclean;
        }

        void CreateTray()
        {
            using var bmp = new Drawing.Bitmap(32, 32);
            using (var g = Drawing.Graphics.FromImage(bmp))
            {
                g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Drawing.Color.Transparent);
                using var accent = new Drawing.SolidBrush(Drawing.Color.FromArgb(34, 211, 238));
                using var dark = new Drawing.SolidBrush(Drawing.Color.FromArgb(7, 10, 14));
                g.FillEllipse(accent, 3, 3, 26, 26);
                g.FillEllipse(dark, 10, 10, 12, 12);
            }
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add(Services.Loc.I.TrayOpen, null, (_, _) => ShowMain());
            menu.Items.Add(Services.Loc.I.TrayToggle, null, (_, _) => _vm!.FiltersEnabled = !_vm.FiltersEnabled);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Services.Loc.I.TrayQuit, null, (_, _) => QuitApp());
            _tray = new Forms.NotifyIcon { Icon = Drawing.Icon.FromHandle(bmp.GetHicon()), Text = Services.Loc.I.DlgTitle+"", Visible = true, ContextMenuStrip = menu };
            _tray.DoubleClick += (_, _) => ShowMain();
        }

        void ShowMain()
        {
            if (_win == null) return;
            if (!_win.IsVisible) _win.Show();
            if (_win.WindowState == WindowState.Minimized) _win.WindowState = WindowState.Normal;
            _win.Activate();
        }

        public static void QuitApp() => ((App)Current).DoQuit();

        void DoQuit()
        {
            Quitting = true;
            Cleanup();
            Shutdown();
        }

        void Cleanup()
        {
            if (_cleaned) return;
            _cleaned = true;
            try { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); } } catch { }
            try { _vm?.Dispose(); } catch { }                       // restaure rampes et saturation
            try { File.Delete(AppPaths.DirtyFlag); } catch { }      // arrêt propre
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Cleanup();
            try { _mutex?.ReleaseMutex(); } catch { }
            base.OnExit(e);
        }
    }
}
