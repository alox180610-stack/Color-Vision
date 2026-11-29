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

        /// <summary>Version des profils d'usine. Augmenter ce numéro réinstalle la liste ci-dessous.</summary>
        public const int FactoryVersion = 2;

        /// <summary>Noms déjà portés par un profil d'usine : ils sont remplacés lors d'une mise à jour.</summary>
        public static readonly string[] LegacyFactoryNames =
        {
            "Default", "Fortnite Competitive", "Fortnite Bright", "Rust", "Valorant", "Custom Profile",
            "Jeu", "Média", "Désaturé", "Froid", "Chaud", "Mode nuit",
        };

        /// <summary>
        /// Points de départ à ajuster selon votre écran et votre goût. Ce ne sont pas des réglages « officiels ».
        /// Rappel : la saturation passe par Windows et agit sur tout le bureau, et elle n'est pas
        /// appliquée dans les jeux en plein écran exclusif.
        /// </summary>
        public static List<Profile> FactoryProfiles()
        {
            static Profile P(string name, string desc, Action<ColorSettings> f)
            { var p = new Profile { Name = name, Description = desc }; f(p.Settings); return p; }
            return new List<Profile>
            {
                P("Jeu", "Couleurs très marquées et ombres relevées : le décor ressort, les silhouettes se détachent.",
                    s => { s.Saturation = 90; s.Contrast = 12; s.Shadows = 32; s.Gamma = 1.08;
                           s.Clarity = 18; s.Highlights = -18; }),
                P("Média", "Films et vidéos : couleurs un peu plus riches, hautes lumières retenues, noirs préservés.",
                    s => { s.Saturation = 20; s.Contrast = 7; s.Shadows = 4; s.Highlights = -8; s.Clarity = 8; }),
                P("Désaturé", "Presque noir et blanc : il ne reste qu'un soupçon de couleur.",
                    s => { s.Saturation = -80; s.Contrast = 6; s.Clarity = 10; s.Highlights = -6; }),
                P("Froid", "Blancs tirés vers le bleu, sans perdre de luminosité.",
                    s => { s.Temperature = -30; s.Exposure = 10; s.Saturation = 8; s.Highlights = -6; }),
                P("Chaud", "Blancs tirés vers l'orange, sans perdre de luminosité.",
                    s => { s.Temperature = 28; s.Exposure = 7; s.Saturation = 8; s.Highlights = -4; }),
                P("Mode nuit", "Pour le soir : nettement plus chaud, moins lumineux, hautes lumières adoucies.",
                    s => { s.Temperature = 48; s.Exposure = -14; s.Brightness = -8; s.Saturation = -12;
                           s.Highlights = -18; s.Gamma = 1.04; }),
            };
        }
    }
}
