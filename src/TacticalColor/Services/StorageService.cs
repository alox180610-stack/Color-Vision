using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>Persistance locale JSON : état de l'application (écrans, raccourcis) et profils.</summary>
    public sealed class StorageService
    {
        static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

        public AppState LoadState()
        {
            try { if (File.Exists(AppPaths.State)) return JsonSerializer.Deserialize<AppState>(File.ReadAllText(AppPaths.State)) ?? new AppState(); }
            catch { /* fichier corrompu : on repart des valeurs par défaut */ }
            return new AppState();
        }

        public void SaveState(AppState s)
        {
            try { AppPaths.WriteAtomic(AppPaths.State, JsonSerializer.Serialize(s, Opts)); } catch { }
        }

        public List<Profile> LoadProfiles()
        {
            try
            {
                if (File.Exists(AppPaths.Profiles))
                {
                    var l = JsonSerializer.Deserialize<List<Profile>>(File.ReadAllText(AppPaths.Profiles));
                    if (l != null && l.Count > 0) return l;
                }
            }
            catch { }
            return FactoryProfiles();
        }

        public void SaveProfiles(IEnumerable<Profile> profiles)
        {
            try { AppPaths.WriteAtomic(AppPaths.Profiles, JsonSerializer.Serialize(profiles, Opts)); } catch { }
        }

        public static void ExportProfile(Profile p, string path, LutLibrary luts)
        {
            var copy = new Profile
            {
                Id = p.Id, Name = p.Name, Description = p.Description, Settings = p.Settings.Clone()
            };
            if (!string.IsNullOrEmpty(p.Settings.LutFile) && File.Exists(luts.PathOf(p.Settings.LutFile)))
            {
                copy.EmbeddedLutName = p.Settings.LutFile;
                copy.EmbeddedLutCube = File.ReadAllText(luts.PathOf(p.Settings.LutFile));
            }
            File.WriteAllText(path, JsonSerializer.Serialize(copy, Opts));
        }

        /// <summary>Importe un profil (nouvel Id pour éviter les collisions). Valide la LUT embarquée avant de l'enregistrer.</summary>
        public static Profile ImportProfile(string path, LutLibrary luts)
        {
            var p = JsonSerializer.Deserialize<Profile>(File.ReadAllText(path)) ?? throw new InvalidDataException("Profil vide.");
            if (string.IsNullOrWhiteSpace(p.Name)) p.Name = Path.GetFileNameWithoutExtension(path);
            p.Id = Guid.NewGuid().ToString("N");
            if (!string.IsNullOrEmpty(p.EmbeddedLutCube))
            {
                var lut = CubeLut.Parse(p.EmbeddedLutCube);
                p.Settings.LutFile = luts.Store(lut, Path.GetFileNameWithoutExtension(p.EmbeddedLutName ?? p.Name));
            }
            p.EmbeddedLutCube = null; p.EmbeddedLutName = null;
            return p;
        }

        /// <summary>Noms des anciens profils d'usine, remplacés une seule fois par ceux ci-dessous.</summary>
        public static readonly string[] LegacyFactoryNames =
        {
            "Default", "Fortnite Competitive", "Fortnite Bright", "Rust", "Valorant", "Custom Profile",
        };

        /// <summary>Points de départ à ajuster selon votre écran et votre goût. Ce ne sont pas des réglages « officiels ».</summary>
        public static List<Profile> FactoryProfiles()
        {
            static Profile P(string name, string desc, Action<ColorSettings> f)
            { var p = new Profile { Name = name, Description = desc }; f(p.Settings); return p; }
            return new List<Profile>
            {
                P("Jeu", "Contraste et ombres relevés pour mieux distinguer les silhouettes.",
                    s => { s.Contrast = 12; s.Saturation = 20; s.Shadows = 32; s.Gamma = 1.12; s.Clarity = 15; }),
                P("Média", "Léger renfort de contraste et de couleur pour les films et les vidéos.",
                    s => { s.Contrast = 8; s.Saturation = 10; s.Highlights = -6; s.Gamma = 1.02; }),
                P("Désaturé", "Image presque en noir et blanc, couleurs très atténuées.",
                    s => { s.Saturation = -70; s.Contrast = 5; }),
                P("Froid", "Blancs tirés vers le bleu.",
                    s => { s.Temperature = -28; s.Tint = -4; }),
                P("Chaud", "Blancs tirés vers l'orange.",
                    s => { s.Temperature = 30; s.Tint = 3; }),
                P("Mode nuit", "Moins lumineux et plus chaud, pour une utilisation le soir.",
                    s => { s.Brightness = -18; s.Temperature = 42; s.Saturation = -10; s.Gamma = 1.05; }),
            };
        }
    }
}
