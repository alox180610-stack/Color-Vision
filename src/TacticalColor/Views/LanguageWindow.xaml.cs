using System.Windows;

namespace TacticalColor.Views
{
    /// <summary>
    /// Posée une seule fois, au tout premier lancement. Le choix est ensuite enregistré
    /// et se change dans Réglages. Cette fenêtre reste bilingue : c'est la seule.
    /// </summary>
    public partial class LanguageWindow : Window
    {
        /// <summary>« fr » ou « en ». Français si la fenêtre est fermée sans choisir.</summary>
        public string Chosen { get; private set; } = "fr";

        public LanguageWindow() => InitializeComponent();

        void Fr_Click(object sender, RoutedEventArgs e) { Chosen = "fr"; Close(); }
        void En_Click(object sender, RoutedEventArgs e) { Chosen = "en"; Close(); }
    }
}
