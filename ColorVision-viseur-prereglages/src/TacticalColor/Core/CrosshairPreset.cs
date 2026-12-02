namespace TacticalColor.Core
{
    /// <summary>
    /// Un viseur tout prêt. N'agit que sur l'allure (forme, dimensions, couleur) : l'écran
    /// ciblé, le décalage et l'état allumé/éteint restent les choix de l'utilisateur.
    /// </summary>
    public sealed class CrosshairPreset
    {
        public string Name { get; init; } = "";
        public string Subtitle { get; init; } = "";
        public CrosshairShape Shape { get; init; } = CrosshairShape.Cross;
        public double Size { get; init; } = 11;
        public double Thickness { get; init; } = 2;
        public double Gap { get; init; } = 4;
        public double DotSize { get; init; } = 3;
        public string Colour { get; init; } = "#FFFFFF";
        public bool Outline { get; init; }

        /// <summary>Applique l'allure du préréglage sans toucher au placement.</summary>
        public void ApplyTo(CrosshairSettings s)
        {
            s.Shape = Shape;
            s.Size = Size;
            s.Thickness = Thickness;
            s.Gap = Gap;
            s.DotSize = DotSize;
            s.Colour = Colour;
            s.Outline = Outline;
        }

        /// <summary>Vrai si les réglages actuels correspondent exactement à ce préréglage.</summary>
        public bool Matches(CrosshairSettings s)
        {
            return s.Shape == Shape
                && Same(s.Size, Size)
                && Same(s.Thickness, Thickness)
                && Same(s.Gap, Gap)
                && (!UsesDot || Same(s.DotSize, DotSize))
                && s.Outline == Outline
                && string.Equals(CrosshairSettings.Normalise(s.Colour),
                                 CrosshairSettings.Normalise(Colour),
                                 System.StringComparison.Ordinal);
        }

        bool UsesDot => Shape is CrosshairShape.Dot or CrosshairShape.CrossDot
                              or CrosshairShape.CircleDot or CrosshairShape.HollowDot;

        static bool Same(double a, double b) => a > b - 0.01 && a < b + 0.01;

        /// <summary>Réglages indépendants servant à dessiner la vignette du préréglage.</summary>
        public CrosshairSettings ToSettings()
        {
            var s = new CrosshairSettings();
            ApplyTo(s);
            s.Opacity = 100;
            return s;
        }
    }
}
