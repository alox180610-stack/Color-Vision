using System;
using System.IO;
using TacticalColor.Core;

// Auto-test du noyau couleur (sans WPF, sans Windows). Lancer : dotnet run --project tests/CoreSelfTest
int fails = 0;
void Check(string name, bool ok, string detail = "")
{
    Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {name} {detail}");
    if (!ok) fails++;
}

// 1. Réglages par défaut = rampe identité, pas de matrice
var def = new ColorPipeline(new ColorSettings(), null);
Check("défaut: rampe identité", def.IsIdentityRamp());
Check("défaut: matrice neutre", def.BuildMatrix5x5() == null);

// 2. Chaque réglage modifie la rampe, dans le bon sens, et reste monotone
double Mid(ColorSettings s, int c = 1) => new ColorPipeline(s, null).BuildRamp()[c * 256 + 128] / 65535.0;
double baseMid = Mid(new ColorSettings());
Check("brightness+ éclaircit", Mid(new ColorSettings { Brightness = 50 }) > baseMid);
Check("brightness- assombrit", Mid(new ColorSettings { Brightness = -50 }) < baseMid);
Check("gamma>1 éclaircit les tons moyens", Mid(new ColorSettings { Gamma = 1.5 }) > baseMid);
Check("exposure+ éclaircit", Mid(new ColorSettings { Exposure = 50 }) > baseMid);
Check("shadows+ relève les ombres",
    new ColorPipeline(new ColorSettings { Shadows = 80 }, null).BuildRamp()[40] > new ColorPipeline(new ColorSettings(), null).BuildRamp()[40]);
Check("highlights- baisse les hautes lumières",
    new ColorPipeline(new ColorSettings { Highlights = -80 }, null).BuildRamp()[230] < new ColorPipeline(new ColorSettings(), null).BuildRamp()[230]);
Check("red+ : R>=B au milieu", Mid(new ColorSettings { Red = 60 }, 0) >= Mid(new ColorSettings { Red = 60 }, 2));
Check("temperature+ : plus chaud (R>B)", Mid(new ColorSettings { Temperature = 80 }, 0) > Mid(new ColorSettings { Temperature = 80 }, 2));
Check("tint+ : moins de vert", Mid(new ColorSettings { Tint = 80 }, 1) < baseMid);
Check("contrast+ : ombres plus sombres", new ColorPipeline(new ColorSettings { Contrast = 60 }, null).BuildRamp()[60] < new ColorPipeline(new ColorSettings(), null).BuildRamp()[60]);
Check("dehaze+ : noirs plus profonds", new ColorPipeline(new ColorSettings { Dehaze = 80 }, null).BuildRamp()[20] <= new ColorPipeline(new ColorSettings(), null).BuildRamp()[20]);
Check("lift+ relève les noirs", new ColorPipeline(new ColorSettings { Lift = new ChannelGrade { Master = 50 } }, null).BuildRamp()[0] > 0);
Check("gain+ : blanc non écrasé (clamp)", new ColorPipeline(new ColorSettings { Gain = new ChannelGrade { Master = 50 } }, null).BuildRamp()[255] == 65535);

// 3. Monotonie sur réglages extrêmes
var rnd = new Random(42);
bool mono = true;
for (int k = 0; k < 200; k++)
{
    var s = new ColorSettings
    {
        Brightness = rnd.Next(-100, 101), Contrast = rnd.Next(-100, 101), Gamma = 0.5 + rnd.NextDouble() * 2,
        Exposure = rnd.Next(-100, 101), Shadows = rnd.Next(-100, 101), Highlights = rnd.Next(-100, 101),
        Midtones = rnd.Next(-100, 101), Clarity = rnd.Next(-100, 101), Dehaze = rnd.Next(-100, 101),
        Temperature = rnd.Next(-100, 101), Tint = rnd.Next(-100, 101), Red = rnd.Next(-100, 101),
    };
    var r = new ColorPipeline(s, null).BuildRamp();
    for (int c = 0; c < 3; c++) for (int i = 1; i < 256; i++) if (r[c * 256 + i] < r[c * 256 + i - 1]) mono = false;
}
Check("rampe monotone (200 réglages aléatoires)", mono);

// 4. Saturation : matrice, -100 => niveaux de gris
var gray = new ColorPipeline(new ColorSettings { Saturation = -100 }, null);
var m = gray.BuildMatrix5x5()!;
Check("saturation -100: matrice présente", m != null);
var (gr, gg, gb) = gray.TransformDisplay(0.9, 0.2, 0.1);
Check("saturation -100: sortie grise", Math.Abs(gr - gg) < 0.01 && Math.Abs(gg - gb) < 0.01, $"({gr:F3},{gg:F3},{gb:F3})");
Check("matrice: alpha et translation à 1", m![18] == 1 && m[24] == 1);

// 5. .cube : aller-retour, 1D, erreurs
var id = CubeLut.Identity(17);
var round = CubeLut.Parse(id.ToCubeText());
Check("cube: aller-retour 3D", round.Is3D && round.Size == 17 && round.Data.Length == id.Data.Length);
var (sr, sg, sb) = round.Sample(0.3, 0.6, 0.9);
Check("cube: LUT identité échantillonne l'identité", Math.Abs(sr - 0.3) < 1e-3 && Math.Abs(sg - 0.6) < 1e-3 && Math.Abs(sb - 0.9) < 1e-3);
var lut1d = CubeLut.Parse("LUT_1D_SIZE 2\n0 0 0\n1 1 1\n");
var (r1, _, _) = lut1d.Sample(0.25, 0, 0);
Check("cube: 1D interpolé", !lut1d.Is3D && Math.Abs(r1 - 0.25) < 1e-6);
bool threw = false; try { CubeLut.Parse("LUT_3D_SIZE 2\n0 0 0\n"); } catch (FormatException) { threw = true; }
Check("cube: fichier tronqué rejeté", threw);
threw = false; try { CubeLut.Parse("pas un cube"); } catch (FormatException) { threw = true; }
Check("cube: texte invalide rejeté", threw);

// 6. LUT inversant le rouge/bleu appliquée via l'axe gris
var swap = CubeLut.Identity(9);
for (int i = 0; i < swap.Data.Length; i += 3) (swap.Data[i], swap.Data[i + 2]) = (swap.Data[i + 2], swap.Data[i]);
var pl = new ColorPipeline(new ColorSettings(), swap);
Check("LUT 3D signalée comme approximée", pl.LutIsApproximated);
var (ir, _, ib) = pl.TransformIdeal(0.9, 0.5, 0.1);
Check("LUT idéale: échange R/B exact", Math.Abs(ir - 0.1) < 0.02 && Math.Abs(ib - 0.9) < 0.02, $"({ir:F2},{ib:F2})");

// 7. Bake : LUT cuite == rendu idéal
var s2 = new ColorSettings { Contrast = 30, Saturation = 20, Temperature = 15, Gamma = 1.2 };
var p2 = new ColorPipeline(s2, null);
var baked = p2.BakeToLut(17, "test");
var (br, bg, bb) = baked.Sample(0.5, 0.25, 0.75);
var (er, eg, eb) = p2.TransformIdeal(0.5, 0.25, 0.75);
Check("bake: LUT exportée ≈ rendu idéal", Math.Abs(br - er) < 0.02 && Math.Abs(bg - eg) < 0.02 && Math.Abs(bb - eb) < 0.02);
var path = Path.Combine(Path.GetTempPath(), "tc_test.cube"); baked.Save(path);
Check("bake: relecture du .cube exporté", CubeLut.Load(path).Size == 17);

// 8. Settings : Clone / CopyFrom / événements
var a = new ColorSettings { Brightness = 12, Gain = new ChannelGrade { R = 7 } };
var b = a.Clone();
Check("clone: valeurs copiées", b.Brightness == 12 && b.Gain.R == 7);
int events = 0; var t = new ColorSettings(); t.Changed += () => events++;
t.CopyFrom(a);
Check("CopyFrom: valeurs + un seul événement", t.Brightness == 12 && t.Gain.R == 7 && events == 1, $"événements={events}");
events = 0; t.Lift.Master = 5;
Check("événement sur réglage imbriqué", events == 1);

Console.WriteLine(fails == 0 ? "\nTOUS LES TESTS PASSENT" : $"\n{fails} ÉCHEC(S)");
return fails == 0 ? 0 : 1;
