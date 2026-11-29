using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TacticalColor.Services;
using TacticalColor.ViewModels;

namespace TacticalColor.Views
{
    public partial class ClassicPage : UserControl
    {
        public ClassicPage() => InitializeComponent();

        void Sub_Checked(object sender, RoutedEventArgs e)
        {
            if (PanelBasic == null || PanelColor == null || PanelTones == null) return; // pendant le chargement
            var tag = ((RadioButton)sender).Tag as string;
            PanelBasic.Visibility = tag == "Basic" ? Visibility.Visible : Visibility.Collapsed;
            PanelColor.Visibility = tag == "Color" ? Visibility.Visible : Visibility.Collapsed;
            PanelTones.Visibility = tag == "Tones" ? Visibility.Visible : Visibility.Collapsed;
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
