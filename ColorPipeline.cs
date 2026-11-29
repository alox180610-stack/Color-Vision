using System;

namespace TacticalColor.Core
{
    /// <summary>
    /// Transforme un ColorSettings (+ LUT optionnelle) en deux éléments appliqués réellement à l'écran :
    ///   1) une matrice 5x5 (saturation)  -> API Windows Magnification (MagSetFullscreenColorEffect), globale au bureau ;
    ///   2) une rampe gamma 3x256 16 bits -> SetDeviceGammaRamp (GDI), indépendante par écran.
    /// Ordre sur l'écran : matrice (composition DWM) PUIS rampe (sortie d'affichage).
    /// Tout ce qui n'est pas séparable par canal (clarté locale, vraie 3D LUT) ne peut pas être appliqué ainsi :
    /// voir les approximations documentées ci-dessous.
    /// </summary>
    public sealed class ColorPipeline
    {
        const double Gm = 2.2; // gamma de travail pour l'exposition
        static readonly double[] Luma = { 0.2126, 0.7152, 0.0722 };

        readonly CubeLut? _lut;
        readonly double _lutStrength;
        readonly double _ev, _bright, _contrast, _gamma, _sh, _mid, _hi, _clar, _dehaze, _sat;
        readonly double[] _wb = new double[3], _lift = new double[3], _gm = new double[3], _gainMul = new double[3];
        ushort[]? _ramp;

        public ColorPipeline(ColorSettings s, CubeLut? lut)
        {
            _lut = lut;
            _lutStrength = Math.Clamp(s.LutStrength / 100.0, 0, 1);
            _ev = Math.Pow(2, s.Exposure / 50.0);                 // -100..100 => -2..+2 stops
            _bright = s.Brightness / 100.0 * 0.20;                // décalage max +-0.2
            _contrast = Math.Max(0.05, 1 + s.Contrast / 100.0);   // 0.05..2
            _gamma = Math.Clamp(s.Gamma, 0.3, 4.0);
            _sh = s.Shadows / 100.0;
            _mid = s.Midtones / 100.0;
            _hi = s.Highlights / 100.0;
            _clar = s.Clarity / 100.0 * 0.5;
            _dehaze = s.Dehaze / 100.0;
            double dehazeSat = _dehaze > 0 ? 1 + 0.30 * _dehaze : 1;
            _sat = Math.Clamp((1 + s.Saturation / 100.0) * dehazeSat, 0, 3);

            double t = s.Temperature / 100.0, ti = s.Tint / 100.0;
            double[] g =
            {
                (1 + 0.25 * t) * (1 + s.Red / 100.0 * 0.5),
                (1 - 0.25 * ti) * (1 + s.Green / 100.0 * 0.5),
                (1 - 0.25 * t) * (1 + s.Blue / 100.0 * 0.5),
            };
            double max = Math.Max(g[0], Math.Max(g[1], g[2]));
            for (int c = 0; c < 3; c++)
            {
                _wb[c] = g[c] / max; // normalisé : on atténue les autres canaux, on ne « brûle » jamais le blanc
                _lift[c] = Math.Clamp(s.Lift.For(c), -200, 200) / 100.0 * 0.20;
                _gainMul[c] = Math.Max(0.1, 1 + Math.Clamp(s.Gain.For(c), -200, 200) / 100.0 * 0.5);
                _gm[c] = Math.Pow(2, Math.Clamp(s.GradeGamma.For(c), -200, 200) / 100.0);
            }
        }

        public double Saturation => _sat;
        public bool HasLut => _lut != null && _lutStrength > 0;
        public bool IsIdentityMatrix => Math.Abs(_sat - 1) < 0.002;
        public bool LutIsApproximated => _lut != null && _lut.Is3D && _lutStrength > 0;

        static double C01(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Courbe par canal (sans LUT). x et résultat dans [0,1].</summary>
        public double Curve(int c, double x)
        {
            double v = C01(x);
            if (Math.Abs(_ev - 1) > 1e-9) v = Math.Pow(Math.Pow(v, Gm) * _ev, 1 / Gm);
            v = C01(v * _wb[c]);
            v = C01(_gainMul[c] * (v + _lift[c] * (1 - v)));
            v = Math.Pow(v, 1.0 / _gm[c]);

            // Shadows / Midtones / Highlights : masques lisses
            double ws = (1 - v) * (1 - v), wh = v * v, wm = 4 * v * (1 - v);
            v = C01(v + 0.25 * (_sh * ws + _mid * wm + _hi * wh));

            // Clarity (APPROXIMATION tonale : courbe en S sur les tons moyens, pas du contraste local)
            if (_clar != 0) v = C01(v + _clar * (v * v * (3 - 2 * v) - v));

            // Dehaze (APPROXIMATION : point noir relevé/abaissé + saturation via la matrice)
            if (_dehaze > 0) { double bp = 0.12 * _dehaze; v = C01((v - bp) / (1 - bp)); }
            else if (_dehaze < 0) { double bp = 0.12 * -_dehaze; v = bp + v * (1 - bp); }

            v = C01((v - 0.5) * _contrast + 0.5 + _bright);
            return Math.Pow(v, 1.0 / _gamma);
        }

        /// <summary>Rampe 16 bits : 256 R, 256 G, 256 B. Monotone croissante (exigé par Windows). LUT projetée sur l'axe gris.</summary>
        public ushort[] BuildRamp()
        {
            if (_ramp != null) return _ramp;
            var ramp = new ushort[768];
            for (int c = 0; c < 3; c++)
            {
                double prev = 0;
                for (int i = 0; i < 256; i++)
                {
                    double v = Curve(c, i / 255.0);
                    if (HasLut) v = ApplyLutGrayAxis(v, c);
                    v = C01(v);
                    if (v < prev) v = prev;
                    prev = v;
                    ramp[c * 256 + i] = (ushort)Math.Round(v * 65535);
                }
            }
            return _ramp = ramp;
        }

        double ApplyLutGrayAxis(double v, int c)
        {
            var (lr, lg, lb) = _lut!.Sample(v, v, v);
            double l = c == 0 ? lr : c == 1 ? lg : lb;
            return v + (l - v) * _lutStrength;
        }

        public static ushort[] IdentityRamp()
        {
            var r = new ushort[768];
            for (int c = 0; c < 3; c++)
                for (int i = 0; i < 256; i++) r[c * 256 + i] = (ushort)(i * 257);
            return r;
        }

        public bool IsIdentityRamp()
        {
            var r = BuildRamp(); var id = IdentityRamp();
            for (int i = 0; i < 768; i++) if (Math.Abs(r[i] - id[i]) > 300) return false;
            return true;
        }

        /// <summary>Matrice 5x5 (convention vecteur-ligne de l'API Magnification) pour la saturation, ou null si neutre.</summary>
        public float[]? BuildMatrix5x5()
        {
            if (IsIdentityMatrix) return null;
            var m = new float[25];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    m[i * 5 + j] = (float)((i == j ? _sat : 0) + (1 - _sat) * Luma[i]);
            m[18] = 1; // alpha
            m[24] = 1; // translation homogène
            return m;
        }

        (double r, double g, double b) ApplySat(double r, double g, double b)
        {
            double l = Luma[0] * r + Luma[1] * g + Luma[2] * b;
            return (C01(l + _sat * (r - l)), C01(l + _sat * (g - l)), C01(l + _sat * (b - l)));
        }

        /// <summary>Ce que l'écran affichera réellement : matrice puis rampe (LUT 3D approximée).</summary>
        public (double r, double g, double b) TransformDisplay(double r, double g, double b)
        {
            var ramp = BuildRamp();
            (r, g, b) = ApplySat(r, g, b);
            return (ramp[(int)Math.Round(r * 255)] / 65535.0,
                    ramp[256 + (int)Math.Round(g * 255)] / 65535.0,
                    ramp[512 + (int)Math.Round(b * 255)] / 65535.0);
        }

        /// <summary>Rendu idéal : saturation, courbes, puis vraie LUT 3D (non réalisable tel quel sur le bureau Windows, mais exportable).</summary>
        public (double r, double g, double b) TransformIdeal(double r, double g, double b)
        {
            (r, g, b) = ApplySat(r, g, b);
            r = Curve(0, r); g = Curve(1, g); b = Curve(2, b);
            if (HasLut)
            {
                var (lr, lg, lb) = _lut!.Sample(r, g, b);
                r += (lr - r) * _lutStrength; g += (lg - g) * _lutStrength; b += (lb - b) * _lutStrength;
            }
            return (C01(r), C01(g), C01(b));
        }

        /// <summary>« Cuit » tous les réglages (+ LUT importée) dans une nouvelle LUT 3D exportable.</summary>
        public CubeLut BakeToLut(int size, string title)
        {
            var data = new float[size * size * size * 3];
            double d = size - 1;
            int i = 0;
            for (int b = 0; b < size; b++)
                for (int g = 0; g < size; g++)
                    for (int r = 0; r < size; r++)
                    {
                        var (outR, outG, outB) = TransformIdeal(r / d, g / d, b / d);
                        data[i++] = (float)outR; data[i++] = (float)outG; data[i++] = (float)outB;
                    }
            return CubeLut.FromData(size, data, title);
        }
    }
}
