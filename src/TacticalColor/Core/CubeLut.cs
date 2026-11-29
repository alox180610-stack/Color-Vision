using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TacticalColor.Core
{
    /// <summary>LUT au format Adobe/Resolve .cube (1D et 3D). Ordre des données 3D : R varie le plus vite.</summary>
    public sealed class CubeLut
    {
        public string Title { get; set; } = "";
        public int Size { get; private set; }
        public bool Is3D { get; private set; }
        public float[] Data { get; private set; } = Array.Empty<float>();
        public double[] DomainMin { get; } = { 0, 0, 0 };
        public double[] DomainMax { get; } = { 1, 1, 1 };

        public static CubeLut Identity(int size)
        {
            var l = new CubeLut { Size = size, Is3D = true, Data = new float[size * size * size * 3] };
            double d = size - 1;
            int i = 0;
            for (int b = 0; b < size; b++)
                for (int g = 0; g < size; g++)
                    for (int r = 0; r < size; r++)
                    { l.Data[i++] = (float)(r / d); l.Data[i++] = (float)(g / d); l.Data[i++] = (float)(b / d); }
            return l;
        }

        public static CubeLut FromData(int size, float[] data, string title)
            => new CubeLut { Size = size, Is3D = true, Data = data, Title = title };

        public static CubeLut Load(string path) => Parse(File.ReadAllText(path));

        public static CubeLut Parse(string text)
        {
            var lut = new CubeLut();
            int size1 = 0, size3 = 0;
            var values = new List<float>();
            var inv = CultureInfo.InvariantCulture;
            int lineNo = 0;
            foreach (var raw in text.Split('\n'))
            {
                lineNo++;
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "TITLE":
                        lut.Title = line.Length > 5 ? line.Substring(5).Trim().Trim('"') : "";
                        continue;
                    case "LUT_1D_SIZE": size1 = int.Parse(parts[1], inv); continue;
                    case "LUT_3D_SIZE": size3 = int.Parse(parts[1], inv); continue;
                    case "DOMAIN_MIN":
                        for (int k = 0; k < 3; k++) lut.DomainMin[k] = double.Parse(parts[1 + k], inv); continue;
                    case "DOMAIN_MAX":
                        for (int k = 0; k < 3; k++) lut.DomainMax[k] = double.Parse(parts[1 + k], inv); continue;
                    case "LUT_1D_INPUT_RANGE":
                    case "LUT_3D_INPUT_RANGE":
                        lut.DomainMin[0] = lut.DomainMin[1] = lut.DomainMin[2] = double.Parse(parts[1], inv);
                        lut.DomainMax[0] = lut.DomainMax[1] = lut.DomainMax[2] = double.Parse(parts[2], inv); continue;
                }
                if (parts.Length < 3) throw new FormatException($"Ligne {lineNo} invalide : \"{line}\"");
                for (int k = 0; k < 3; k++)
                {
                    if (!float.TryParse(parts[k], NumberStyles.Float, inv, out var f))
                        throw new FormatException($"Ligne {lineNo} : valeur non numérique \"{parts[k]}\"");
                    values.Add(f);
                }
            }
            if (size3 > 0) { lut.Is3D = true; lut.Size = size3; }
            else if (size1 > 0) { lut.Is3D = false; lut.Size = size1; }
            else throw new FormatException("LUT_1D_SIZE ou LUT_3D_SIZE manquant.");
            if (lut.Size < 2) throw new FormatException("Taille de LUT invalide.");
            int expected = (lut.Is3D ? lut.Size * lut.Size * lut.Size : lut.Size) * 3;
            if (values.Count != expected)
                throw new FormatException($"Nombre de valeurs incorrect : {values.Count / 3} entrées lues, {expected / 3} attendues.");
            lut.Data = values.ToArray();
            return lut;
        }

        public string ToCubeText()
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("TITLE \"").Append(string.IsNullOrWhiteSpace(Title) ? "Tactical Color" : Title).Append("\"\n");
            sb.Append(Is3D ? "LUT_3D_SIZE " : "LUT_1D_SIZE ").Append(Size.ToString(inv)).Append('\n');
            sb.Append(string.Format(inv, "DOMAIN_MIN {0} {1} {2}\n", DomainMin[0], DomainMin[1], DomainMin[2]));
            sb.Append(string.Format(inv, "DOMAIN_MAX {0} {1} {2}\n", DomainMax[0], DomainMax[1], DomainMax[2]));
            for (int i = 0; i < Data.Length; i += 3)
                sb.Append(Data[i].ToString("0.000000", inv)).Append(' ')
                  .Append(Data[i + 1].ToString("0.000000", inv)).Append(' ')
                  .Append(Data[i + 2].ToString("0.000000", inv)).Append('\n');
            return sb.ToString();
        }

        public void Save(string path) => File.WriteAllText(path, ToCubeText(), new UTF8Encoding(false));

        /// <summary>Échantillonne la LUT (trilinéaire en 3D, linéaire par canal en 1D).</summary>
        public (double r, double g, double b) Sample(double r, double g, double b)
        {
            double n = Size - 1;
            double fr = Norm(r, 0) * n, fg = Norm(g, 1) * n, fb = Norm(b, 2) * n;
            if (!Is3D) return (Lerp1D(fr, 0), Lerp1D(fg, 1), Lerp1D(fb, 2));

            int r0 = (int)Math.Floor(fr), g0 = (int)Math.Floor(fg), b0 = (int)Math.Floor(fb);
            int r1 = Math.Min(r0 + 1, Size - 1), g1 = Math.Min(g0 + 1, Size - 1), b1 = Math.Min(b0 + 1, Size - 1);
            double dr = fr - r0, dg = fg - g0, db = fb - b0;
            var o = new double[3];
            for (int c = 0; c < 3; c++)
            {
                double c000 = At(r0, g0, b0, c), c100 = At(r1, g0, b0, c), c010 = At(r0, g1, b0, c), c110 = At(r1, g1, b0, c);
                double c001 = At(r0, g0, b1, c), c101 = At(r1, g0, b1, c), c011 = At(r0, g1, b1, c), c111 = At(r1, g1, b1, c);
                double c00 = c000 + (c100 - c000) * dr, c10 = c010 + (c110 - c010) * dr;
                double c01 = c001 + (c101 - c001) * dr, c11 = c011 + (c111 - c011) * dr;
                double c0 = c00 + (c10 - c00) * dg, c1 = c01 + (c11 - c01) * dg;
                o[c] = c0 + (c1 - c0) * db;
            }
            return (o[0], o[1], o[2]);
        }

        double Norm(double v, int c)
        {
            double span = DomainMax[c] - DomainMin[c];
            if (span <= 0) return 0;
            double t = (v - DomainMin[c]) / span;
            return t < 0 ? 0 : t > 1 ? 1 : t;
        }

        double At(int r, int g, int b, int c) => Data[((b * Size + g) * Size + r) * 3 + c];

        double Lerp1D(double f, int c)
        {
            int i0 = (int)Math.Floor(f);
            int i1 = Math.Min(i0 + 1, Size - 1);
            double d = f - i0;
            return Data[i0 * 3 + c] + (Data[i1 * 3 + c] - Data[i0 * 3 + c]) * d;
        }
    }
}
