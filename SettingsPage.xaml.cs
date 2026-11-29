using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TacticalColor.Services;
using TacticalColor.ViewModels;

namespace TacticalColor.Views
{
    public partial class SettingsPage : UserControl
    {
        public SettingsPage() => InitializeComponent();

        /// <summary>Enregistreur de raccourci : capture la combinaison pressée dans le champ.</summary>
        void Hotkey_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            if (DataContext is not MainViewModel vm) return;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
                or Key.LWin or Key.RWin or Key.None or Key.ImeProcessed or Key.DeadCharProcessed) return;

            int which = int.Parse((string)((FrameworkElement)sender).Tag);
            if (key == Key.Back) { vm.SetHotkey(which, new HotkeyBinding { Key = "None" }); return; }

            var m = Keyboard.Modifiers;
            bool isF = key >= Key.F1 && key <= Key.F24;
            if (m == ModifierKeys.None && !isF)
            {
                vm.StatusText = "Ajoutez Ctrl, Alt ou Maj à la touche (sauf pour F1 à F24).";
                return;
            }
            vm.SetHotkey(which, new HotkeyBinding
            {
                Ctrl = m.HasFlag(ModifierKeys.Control), Alt = m.HasFlag(ModifierKeys.Alt),
                Shift = m.HasFlag(ModifierKeys.Shift), Win = m.HasFlag(ModifierKeys.Windows),
                Key = key.ToString()
            });
        }
    }
}
