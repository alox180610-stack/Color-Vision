using System.Windows;

namespace TacticalColor.Views
{
    /// <summary>Petit écran affiché le temps que les écrans soient détectés et les filtres préparés.</summary>
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
            DataContext = Services.Loc.I;
        }
    }
}
