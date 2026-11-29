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
        bool _cleaned;
        public static bool Quitting { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            _mutex = new Mutex(true, "TacticalColor.SingleInstance", out bool created);
            if (!created)
            {
                MessageBox.Show("Tactical Color est déjà lancé (voir la zone de notification).", "Tactical Color");
                Shutdown();
                return;
            }
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            AppPaths.Ensure();
            bool unclean = File.Exists(AppPaths.DirtyFlag);
            File.WriteAllText(AppPaths.DirtyFlag, DateTime.Now.ToString("o"));

            DispatcherUnhandledException += (_, ex) =>
            {
                try { File.AppendAllText(Path.Combine(AppPaths.Root, "crash.log"), $"{DateTime.Now:o}\n{ex.Exception}\n\n"); } catch { }
                try { _splash?.Close(); } catch { }
                Cleanup();
                MessageBox.Show("Erreur inattendue. Les réglages d'affichage ont été restaurés.\n\n" + ex.Exception.Message, "Tactical Color", MessageBoxButton.OK, MessageBoxImage.Error);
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
            _vm = new MainViewModel(unclean);
            _win = new Views.MainWindow(_vm);
            MainWindow = _win;
            _vm.AttachWindow(_win);
            _vm.OpenRequested += ShowMain;
            CreateTray();

            try { _splash?.Close(); } catch { }
            _splash = null;

            if (!e.Args.Contains("--minimized"))
            {
                _win.Show();
                if (_vm.StartupSound) StartupChime.Play();
            }
            if (unclean) _vm.StatusText = "Le dernier arrêt n'était pas propre : les rampes gamma de référence ont été réinitialisées.";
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
            menu.Items.Add("Ouvrir Tactical Color", null, (_, _) => ShowMain());
            menu.Items.Add("Activer / désactiver les filtres", null, (_, _) => _vm!.FiltersEnabled = !_vm.FiltersEnabled);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Quitter (restaure l'affichage)", null, (_, _) => QuitApp());
            _tray = new Forms.NotifyIcon { Icon = Drawing.Icon.FromHandle(bmp.GetHicon()), Text = "Tactical Color", Visible = true, ContextMenuStrip = menu };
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
