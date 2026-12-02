using System;
using System.Text.Json.Serialization;

namespace TacticalColor.Core
{
    /// <summary>Formes de viseur dessinées par l'application (aucune image externe).</summary>
    public enum CrosshairShape { Cross, CrossDot, Dot, Circle, CircleDot, T, X, Hollow, HollowDot }

    /// <summary>Sur quel écran afficher le viseur.</summary>
    public enum CrosshairTarget { Primary, Selected, All }

    /// <summary>
    /// Réglages du viseur superposé. C'est une simple fenêtre transparente posée au-dessus
    /// de l'écran : rien n'est injecté dans un jeu, aucun fichier de jeu n'est touché.
    /// </summary>
    public sealed class CrosshairSettings : ObservableObject
    {
        public event Action? Changed;

        bool _enabled;
        bool _outline = true;
        CrosshairShape _shape = CrosshairShape.CrossDot;
        CrosshairTarget _target = CrosshairTarget.Primary;
        double _size = 11, _thickness = 2, _gap = 4, _dotSize = 3, _opacity = 90, _offsetX, _offsetY;
        string _colour = "#22D3EE";

        public CrosshairSettings()
        {
            PropertyChanged += (_, _) => Changed?.Invoke();
        }

        public bool Enabled { get => _enabled; set => Set(ref _enabled, value); }

        /// <summary>Contour noir autour du viseur, pour qu'il reste visible sur fond clair.</summary>
        public bool Outline { get => _outline; set => Set(ref _outline, value); }

        public CrosshairShape Shape
        {
            get => _shape;
            set { if (Set(ref _shape, value)) RaiseShapeFlags(); }
        }

        public CrosshairTarget Target
        {
            get => _target;
            set { if (Set(ref _target, value)) RaiseTargetFlags(); }
        }

        /// <summary>Longueur d'une branche, en pixels écran (1 à 60).</summary>
        public double Size { get => _size; set => Set(ref _size, Clamp(value, 1, 60)); }
        /// <summary>Épaisseur du trait, en pixels écran (1 à 10).</summary>
        public double Thickness { get => _thickness; set => Set(ref _thickness, Clamp(value, 1, 10)); }
        /// <summary>Vide laissé au centre, en pixels écran (0 à 30).</summary>
        public double Gap { get => _gap; set => Set(ref _gap, Clamp(value, 0, 30)); }
        /// <summary>Diamètre du point central, en pixels écran (1 à 12).</summary>
        public double DotSize { get => _dotSize; set => Set(ref _dotSize, Clamp(value, 1, 12)); }
        /// <summary>Opacité en pourcentage (10 à 100).</summary>
        public double Opacity { get => _opacity; set => Set(ref _opacity, Clamp(value, 10, 100)); }
        /// <summary>Décalage horizontal par rapport au centre de l'écran, en pixels (-300 à 300).</summary>
        public double OffsetX { get => _offsetX; set => Set(ref _offsetX, Clamp(value, -300, 300)); }
        /// <summary>Décalage vertical par rapport au centre de l'écran, en pixels (-300 à 300).</summary>
        public double OffsetY { get => _offsetY; set => Set(ref _offsetY, Clamp(value, -300, 300)); }

        /// <summary>Couleur au format #RRGGBB. Une valeur invalide est refusée, l'ancienne est conservée.</summary>
        public string Colour
        {
            get => _colour;
            set
            {
                var v = Normalise(value);
                if (v == null) { Raise(nameof(Colour)); return; }
                Set(ref _colour, v);
            }
        }

        // --- Drapeaux pour les boutons radio de l'interface (évite un convertisseur XAML) ---
        [JsonIgnore] public bool ShapeCross { get => _shape == CrosshairShape.Cross; set { if (value) Shape = CrosshairShape.Cross; } }
        [JsonIgnore] public bool ShapeCrossDot { get => _shape == CrosshairShape.CrossDot; set { if (value) Shape = CrosshairShape.CrossDot; } }
        [JsonIgnore] public bool ShapeDot { get => _shape == CrosshairShape.Dot; set { if (value) Shape = CrosshairShape.Dot; } }
        [JsonIgnore] public bool ShapeCircle { get => _shape == CrosshairShape.Circle; set { if (value) Shape = CrosshairShape.Circle; } }
        [JsonIgnore] public bool ShapeCircleDot { get => _shape == CrosshairShape.CircleDot; set { if (value) Shape = CrosshairShape.CircleDot; } }
        [JsonIgnore] public bool ShapeT { get => _shape == CrosshairShape.T; set { if (value) Shape = CrosshairShape.T; } }
        [JsonIgnore] public bool ShapeX { get => _shape == CrosshairShape.X; set { if (value) Shape = CrosshairShape.X; } }
        [JsonIgnore] public bool ShapeHollow { get => _shape == CrosshairShape.Hollow; set { if (value) Shape = CrosshairShape.Hollow; } }
        [JsonIgnore] public bool ShapeHollowDot { get => _shape == CrosshairShape.HollowDot; set { if (value) Shape = CrosshairShape.HollowDot; } }

        [JsonIgnore] public bool TargetPrimary { get => _target == CrosshairTarget.Primary; set { if (value) Target = CrosshairTarget.Primary; } }
        [JsonIgnore] public bool TargetSelected { get => _target == CrosshairTarget.Selected; set { if (value) Target = CrosshairTarget.Selected; } }
        [JsonIgnore] public bool TargetAll { get => _target == CrosshairTarget.All; set { if (value) Target = CrosshairTarget.All; } }

        void RaiseShapeFlags()
        {
            Raise(nameof(ShapeCross)); Raise(nameof(ShapeCrossDot)); Raise(nameof(ShapeDot));
            Raise(nameof(ShapeCircle)); Raise(nameof(ShapeCircleDot)); Raise(nameof(ShapeT));
            Raise(nameof(ShapeX)); Raise(nameof(ShapeHollow)); Raise(nameof(ShapeHollowDot));
            Raise(nameof(UsesGap)); Raise(nameof(UsesDot));
        }

        void RaiseTargetFlags()
        {
            Raise(nameof(TargetPrimary)); Raise(nameof(TargetSelected)); Raise(nameof(TargetAll));
        }

        /// <summary>Vrai pour les formes où l'écart central a un effet.</summary>
        [JsonIgnore] public bool UsesGap => _shape is CrosshairShape.Cross or CrosshairShape.CrossDot or CrosshairShape.T or CrosshairShape.X;
        /// <summary>Vrai pour les formes qui comportent un point central.</summary>
        [JsonIgnore] public bool UsesDot => _shape is CrosshairShape.Dot or CrosshairShape.CrossDot
                                                  or CrosshairShape.CircleDot or CrosshairShape.HollowDot;

        public void Reset()
        {
            Shape = CrosshairShape.CrossDot;
            Size = 11; Thickness = 2; Gap = 4; DotSize = 3; Opacity = 90;
            OffsetX = 0; OffsetY = 0;
            Outline = true;
            Colour = "#22D3EE";
        }

        public void CopyFrom(CrosshairSettings o)
        {
            Enabled = o.Enabled; Shape = o.Shape; Target = o.Target;
            Size = o.Size; Thickness = o.Thickness; Gap = o.Gap; DotSize = o.DotSize;
            Opacity = o.Opacity; OffsetX = o.OffsetX; OffsetY = o.OffsetY;
            Outline = o.Outline; Colour = o.Colour;
        }

        static double Clamp(double v, double lo, double hi)
        {
            if (double.IsNaN(v)) return lo;
            return v < lo ? lo : v > hi ? hi : v;
        }

        /// <summary>Renvoie « #RRGGBB » en majuscules, ou null si la chaîne n'est pas une couleur valide.</summary>
        public static string? Normalise(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            var t = s.Trim();
            if (t[0] == '#') t = t.Substring(1);
            if (t.Length == 3)
            {
                var sb = new char[6];
                for (int i = 0; i < 3; i++) { sb[i * 2] = t[i]; sb[i * 2 + 1] = t[i]; }
                t = new string(sb);
            }
            if (t.Length != 6) return null;
            foreach (var c in t)
                if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) return null;
            return "#" + t.ToUpperInvariant();
        }
    }
}
