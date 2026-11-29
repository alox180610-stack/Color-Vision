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

        /// <summary>Points de départ à ajuster selon votre écran et votre goût. Ce ne sont pas des réglages « officiels » de jeu.</summary>
        public static List<Profile> FactoryProfiles()
        {
            static Profile P(string name, string desc, Action<ColorSettings> f)
            { var p = new Profile { Name = name, Description = desc }; f(p.Settings); return p; }
            return new List<Profile>
            {
                P("Default", "Aucun changement : rendu neutre.", s => { }),
                P("Fortnite Competitive", "Contraste et saturation en hausse, ombres relevées pour repérer les silhouettes.",
                    s => { s.Contrast = 12; s.Saturation = 25; s.Shadows = 30; s.Gamma = 1.12; s.Clarity = 15; }),
                P("Fortnite Bright", "Image plus lumineuse, détails dans les zones sombres.",
                    s => { s.Brightness = 12; s.Exposure = 10; s.Shadows = 40; s.Gamma = 1.2; s.Saturation = 15; s.Dehaze = 10; }),
                P("Rust", "Ombres et nuits plus lisibles, légère réduction de voile.",
                    s => { s.Shadows = 45; s.Gamma = 1.25; s.Contrast = 10; s.Dehaze = 25; s.Saturation = 10; }),
                P("Valorant", "Couleurs plus marquées pour distinguer les contours ennemis.",
                    s => { s.Saturation = 20; s.Contrast = 10; s.Clarity = 20; s.Gamma = 1.05; s.Highlights = -8; }),
                P("Custom Profile", "Profil libre à personnaliser.", s => { }),
            };
        }
    }
}
