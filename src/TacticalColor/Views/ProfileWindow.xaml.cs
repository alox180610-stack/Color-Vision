using System.Windows;
using TacticalColor.ViewModels;

namespace TacticalColor.Views
{
    /// <summary>
    /// Modification du profil local. Le pseudo est enregistré au fur et à mesure de la
    /// frappe, la photo au moment où elle est choisie : le bouton ne fait que fermer.
    /// </summary>
    public partial class ProfileWindow : Window
    {
        readonly MainViewModel _vm;

        public ProfileWindow(MainViewModel vm)
        {
            _vm = vm;
            InitializeComponent();
            DataContext = vm;
        }

        void Pick_Click(object sender, RoutedEventArgs e) => _vm.PickAvatar();
        void Remove_Click(object sender, RoutedEventArgs e) => _vm.RemoveAvatar();
        void Done_Click(object sender, RoutedEventArgs e) => Close();
    }
}
