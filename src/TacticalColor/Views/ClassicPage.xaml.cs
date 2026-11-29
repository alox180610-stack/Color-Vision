using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TacticalColor.Services;
using TacticalColor.ViewModels;

namespace TacticalColor.Views
{
    public partial class ClassicPage : UserControl
    {
        const string ChevronUp = "", ChevronDown = "";

        public ClassicPage() => InitializeComponent();

        /// <summary>Replie ou déplie une section de réglages.</summary>
        void Section_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn) return;
            FrameworkElement? panel = (btn.Tag as string) switch
            {
                "Basic" => PanelBasic,
                "Color" => PanelColor,
                "Tones" => PanelTones,
                _ => null
            };
            if (panel == null) return;
            bool open = panel.Visibility == Visibility.Visible;
            panel.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
            btn.Content = open ? ChevronDown : ChevronUp;
        }

        /// <summary>Un clic sur un profil l'applique à l'écran ciblé.</summary>
        void Profiles_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is not DependencyObject src) return;
            var item = ItemsControl.ContainerFromElement((ListBox)sender, src) as ListBoxItem;
            if (item?.DataContext is Profile p && DataContext is MainViewModel vm)
            {
                vm.SelectedProfile = p;
                vm.ApplyProfileCommand.Execute(null);
            }
        }
    }
}
