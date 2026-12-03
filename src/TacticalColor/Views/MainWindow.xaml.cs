using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using TacticalColor.ViewModels;

namespace TacticalColor.Views
{
    public partial class MainWindow : Window
    {
        readonly MainViewModel _vm;
        FrameworkElement? _currentPage;

        public MainWindow(MainViewModel vm)
        {
            _vm = vm;
            InitializeComponent();
            DataContext = vm;
            _currentPage = PageClassic;
            StateChanged += (_, _) =>
            {
                bool max = WindowState == WindowState.Maximized;
                Root.Margin = max ? new Thickness(SystemParameters.WindowResizeBorderThickness.Left + 1) : new Thickness(0);
                MaxButton.Content = max ? "\uE923" : "\uE922";
            };
        }

        void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded && PageHost == null) return;
            FrameworkElement? next = ((RadioButton)sender).Tag?.ToString() switch
            {
                "Classic" => PageClassic,
                "Crosshair" => PageCrosshair,
                "Advanced" => PageAdvanced,
                "Profiles" => PageProfiles,
                "Displays" => PageDisplays,
                "Settings" => PageSettings,
                _ => null
            };
            if (next == null || next == _currentPage) return;
            if (_currentPage != null) _currentPage.Visibility = Visibility.Collapsed;
            next.Visibility = Visibility.Visible;
            _currentPage = next;

            // Transition courte : fondu + léger glissement horizontal
            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180));
            var slide = new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(220)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
            next.BeginAnimation(OpacityProperty, fade);
            PageShift.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, slide);
        }

        void Profile_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_vm.OpenProfileCommand.CanExecute(null)) _vm.OpenProfileCommand.Execute(null);
        }

        void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        void Maximize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        void Close_Click(object sender, RoutedEventArgs e) => Close();

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!App.Quitting && _vm.MinimizeToTray)
            {
                e.Cancel = true;
                Hide(); // l'application reste active dans la zone de notification, les filtres restent appliqués
                return;
            }
            base.OnClosing(e);
            if (!e.Cancel && !App.Quitting) App.QuitApp();
        }
    }
}
