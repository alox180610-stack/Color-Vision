using System;
using System.Text.Json;

namespace TacticalColor.Core
{
    /// <summary>Réglage Master + R/G/B (-100..100) pour Lift, Gamma, Gain.</summary>
    public sealed class ChannelGrade : ObservableObject
    {
        double _m, _r, _g, _b;
        public double Master { get => _m; set => Set(ref _m, value); }
        public double R { get => _r; set => Set(ref _r, value); }
        public double G { get => _g; set => Set(ref _g, value); }
        public double B { get => _b; set => Set(ref _b, value); }
        public void Reset() { Master = 0; R = 0; G = 0; B = 0; }
        public double For(int channel) => Master + (channel == 0 ? R : channel == 1 ? G : B);
    }

    /// <summary>
    /// Tous les réglages couleur d'UN écran. Les pages Classic et Advanced modifient ce même objet
    /// (Exposure, Contrast, Saturation, Shadows, Highlights, Temperature, Tint sont partagés).
    /// </summary>
    public sealed class ColorSettings : ObservableObject
    {
        public event Action? Changed;
        bool _suspend;

        double _brightness, _contrast, _gamma = 1.0, _saturation, _exposure, _shadows, _highlights,
               _midtones, _clarity, _dehaze, _temperature, _tint, _red, _green, _blue;
        double _lutStrength = 100;
        string? _lutFile;
        ChannelGrade _lift = new(), _gradeGamma = new(), _gain = new();

        public ColorSettings()
        {
            PropertyChanged += (_, _) => { if (!_suspend) Changed?.Invoke(); };
            Hook(_lift); Hook(_gradeGamma); Hook(_gain);
        }

        void Hook(ChannelGrade g) => g.PropertyChanged += (_, _) => { if (!_suspend) Changed?.Invoke(); };

        // ---- Classic (-100..100 sauf Gamma 0.5..2.5) ----
        public double Brightness { get => _brightness; set => Set(ref _brightness, value); }
        public double Contrast { get => _contrast; set => Set(ref _contrast, value); }
        public double Gamma { get => _gamma; set => Set(ref _gamma, value); }
        public double Saturation { get => _saturation; set => Set(ref _saturation, value); }
        public double Exposure { get => _exposure; set => Set(ref _exposure, value); }
        public double Shadows { get => _shadows; set => Set(ref _shadows, value); }
        public double Highlights { get => _highlights; set => Set(ref _highlights, value); }
        public double Midtones { get => _midtones; set => Set(ref _midtones, value); }
        public double Clarity { get => _clarity; set => Set(ref _clarity, value); }
        public double Dehaze { get => _dehaze; set => Set(ref _dehaze, value); }
        public double Temperature { get => _temperature; set => Set(ref _temperature, value); }
        public double Tint { get => _tint; set => Set(ref _tint, value); }
        public double Red { get => _red; set => Set(ref _red, value); }
        public double Green { get => _green; set => Set(ref _green, value); }
        public double Blue { get => _blue; set => Set(ref _blue, value); }

        // ---- Advanced ----
        public ChannelGrade Lift { get => _lift; set { _lift = value ?? new(); Hook(_lift); Raise(); } }
        public ChannelGrade GradeGamma { get => _gradeGamma; set { _gradeGamma = value ?? new(); Hook(_gradeGamma); Raise(); } }
        public ChannelGrade Gain { get => _gain; set { _gain = value ?? new(); Hook(_gain); Raise(); } }
        /// <summary>Nom du fichier .cube dans la bibliothèque de LUT (null = aucune).</summary>
        public string? LutFile { get => _lutFile; set => Set(ref _lutFile, value); }
        public double LutStrength { get => _lutStrength; set => Set(ref _lutStrength, value); }

        public void Reset() => CopyFrom(new ColorSettings());

        /// <summary>Copie toutes les valeurs dans CET objet (les liaisons XAML restent valides) et notifie une seule fois.</summary>
        public void CopyFrom(ColorSettings o)
        {
            _suspend = true;
            try
            {
                foreach (var p in typeof(ColorSettings).GetProperties())
                {
                    if (!p.CanRead || !p.CanWrite) continue;
                    if (p.PropertyType == typeof(ChannelGrade))
                    {
                        var src = (ChannelGrade)p.GetValue(o)!;
                        var dst = (ChannelGrade)p.GetValue(this)!;
                        dst.Master = src.Master; dst.R = src.R; dst.G = src.G; dst.B = src.B;
                    }
                    else p.SetValue(this, p.GetValue(o));
                }
            }
            finally { _suspend = false; }
            Raise(string.Empty); // rafraîchit toutes les liaisons et notifie Changed une fois
        }

        public ColorSettings Clone()
        {
            var json = JsonSerializer.Serialize(this);
            return JsonSerializer.Deserialize<ColorSettings>(json) ?? new ColorSettings();
        }
    }
}
