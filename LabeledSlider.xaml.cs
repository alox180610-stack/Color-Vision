using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TacticalColor.Views
{
    /// <summary>Curseur précis : titre, valeur numérique éditable, double-clic pour réinitialiser.</summary>
    public partial class LabeledSlider : UserControl
    {
        bool _sync;

        static DependencyProperty Reg(string n, object def, PropertyChangedCallback? cb = null, bool twoWay = false) =>
            DependencyProperty.Register(n, def.GetType(), typeof(LabeledSlider),
                new FrameworkPropertyMetadata(def, twoWay ? FrameworkPropertyMetadataOptions.BindsTwoWayByDefault : FrameworkPropertyMetadataOptions.None, cb));

        public static readonly DependencyProperty HeaderProperty = Reg(nameof(Header), "", (d, _) => ((LabeledSlider)d).Sync());
        public static readonly DependencyProperty ValueProperty = Reg(nameof(Value), 0.0, (d, _) => ((LabeledSlider)d).Sync(), true);
        public static readonly DependencyProperty MinimumProperty = Reg(nameof(Minimum), -100.0, (d, _) => ((LabeledSlider)d).Sync());
        public static readonly DependencyProperty MaximumProperty = Reg(nameof(Maximum), 100.0, (d, _) => ((LabeledSlider)d).Sync());
        public static readonly DependencyProperty DefaultValueProperty = Reg(nameof(DefaultValue), 0.0);
        public static readonly DependencyProperty StepProperty = Reg(nameof(Step), 1.0, (d, _) => ((LabeledSlider)d).Sync());
        public static readonly DependencyProperty FormatProperty = Reg(nameof(Format), "+0;-0;0", (d, _) => ((LabeledSlider)d).Sync());

        public string Header { get => (string)GetValue(HeaderProperty); set => SetValue(HeaderProperty, value); }
        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
        public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
        public double DefaultValue { get => (double)GetValue(DefaultValueProperty); set => SetValue(DefaultValueProperty, value); }
        public double Step { get => (double)GetValue(StepProperty); set => SetValue(StepProperty, value); }
        public string Format { get => (string)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

        public LabeledSlider()
        {
            InitializeComponent();
            Loaded += (_, _) => Sync();
        }

        /// <summary>Toutes les mises à jour programmatiques passent ici, protégées par _sync, pour que la contrainte
        /// de plage du Slider n'écrase jamais la valeur liée aux réglages.</summary>
        void Sync()
        {
            if (Sld == null) return;
            _sync = true;
            try
            {
                HeaderText.Text = Header;
                Sld.Minimum = Minimum; Sld.Maximum = Maximum;
                Sld.TickFrequency = Step <= 0 ? 1 : Step;
                Sld.SmallChange = Sld.TickFrequency; Sld.LargeChange = Sld.TickFrequency * 5;
                Sld.Value = Value;
                if (!ValueBox.IsKeyboardFocused) ValueBox.Text = Value.ToString(Format, CultureInfo.InvariantCulture);
            }
            finally { _sync = false; }
        }

        void Sld_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_sync) return;
            Value = Math.Round(e.NewValue, 4);
        }

        void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2) Value = DefaultValue;
        }

        void ValueBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) { Commit(); Keyboard.ClearFocus(); e.Handled = true; }
            else if (e.Key == Key.Escape) { Keyboard.ClearFocus(); Sync(); e.Handled = true; }
        }

        void ValueBox_LostFocus(object sender, RoutedEventArgs e) { Commit(); Sync(); }

        void Commit()
        {
            var t = ValueBox.Text.Trim().Replace(',', '.');
            if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                Value = Math.Clamp(Math.Round(v, 4), Minimum, Maximum);
        }
    }
}
