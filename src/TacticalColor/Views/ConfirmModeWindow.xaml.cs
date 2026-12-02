using System;
using System.Windows;
using System.Windows.Threading;
using TacticalColor.Services;

namespace TacticalColor.Views
{
    /// <summary>
    /// Demande de garder la nouvelle résolution, avec un compte à rebours. Sans réponse,
    /// la fenêtre se ferme en répondant « non » : c'est le filet de sécurité si l'écran
    /// reste noir parce que le mode choisi n'est pas réellement affichable.
    /// </summary>
    public partial class ConfirmModeWindow : Window
    {
        const double BarWidth = 400;

        readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
        readonly int _totalMs;
        int _leftMs;
        bool _answered;

        ConfirmModeWindow(string mode, int seconds)
        {
            InitializeComponent();

            var loc = Loc.I;
            TitleText.Text = loc.ResKeepTitle;
            ModeText.Text = mode;
            HintText.Text = loc.ResKeepHint;
            KeepBtn.Content = loc.ResKeep;

            _totalMs = Math.Max(1000, seconds * 1000);
            _leftMs = _totalMs;
            UpdateCountdown();

            _timer.Tick += (_, _) =>
            {
                _leftMs -= 100;
                if (_leftMs <= 0) { Answer(false); return; }
                UpdateCountdown();
            };

            Loaded += (_, _) => _timer.Start();
            Closed += (_, _) => _timer.Stop();
        }

        void UpdateCountdown()
        {
            int s = Math.Max(0, (int)Math.Ceiling(_leftMs / 1000.0));
            RevertBtn.Content = Loc.I.ResRevertIn(s);
            Bar.Width = BarWidth * Math.Max(0, Math.Min(1, _leftMs / (double)_totalMs));
        }

        void Keep_Click(object sender, RoutedEventArgs e) => Answer(true);
        void Revert_Click(object sender, RoutedEventArgs e) => Answer(false);

        void Answer(bool keep)
        {
            if (_answered) return;
            _answered = true;
            _timer.Stop();
            try { DialogResult = keep; } catch { }
            Close();
        }

        /// <summary>
        /// Affiche la demande et renvoie vrai si l'utilisateur garde la résolution.
        /// Renvoie faux s'il refuse, s'il ne répond pas à temps, ou si la fenêtre ne peut
        /// pas s'ouvrir : dans le doute on revient en arrière.
        /// </summary>
        public static bool Ask(Window? owner, string mode, int seconds)
        {
            try
            {
                var w = new ConfirmModeWindow(mode, seconds);
                if (owner != null && owner.IsVisible) w.Owner = owner;
                return w.ShowDialog() == true;
            }
            catch
            {
                return false;
            }
        }
    }
}
