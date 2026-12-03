using System;
using System.IO;

namespace TacticalColor.Services
{
    internal static class AppPaths
    {
        public static readonly string Root =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ColorVision");

        /// <summary>Ancien dossier, du temps où l'application s'appelait Tactical Color.</summary>
        static readonly string LegacyRoot =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TacticalColor");

        public static string Luts => Path.Combine(Root, "luts");
        public static string State => Path.Combine(Root, "state.json");
        public static string Profiles => Path.Combine(Root, "profiles.json");
        public static string DirtyFlag => Path.Combine(Root, "running.flag");
        /// <summary>Photo de profil, enregistrée en PNG carré de 160 px.</summary>
        public static string Avatar => Path.Combine(Root, "avatar.png");

        public static void Ensure()
        {
            bool first = !Directory.Exists(Root);
            Directory.CreateDirectory(Root);
            Directory.CreateDirectory(Luts);
            if (first) MigrateLegacy();
        }

        /// <summary>
        /// Au tout premier démarrage sous le nom Color Vision, reprend les profils, les LUT et les
        /// réglages laissés par l'ancienne version. L'ancien dossier n'est pas supprimé.
        /// </summary>
        static void MigrateLegacy()
        {
            try
            {
                if (!Directory.Exists(LegacyRoot)) return;
                foreach (var name in new[] { "state.json", "profiles.json" })
                {
                    var src = Path.Combine(LegacyRoot, name);
                    if (File.Exists(src)) File.Copy(src, Path.Combine(Root, name), false);
                }
                var oldLuts = Path.Combine(LegacyRoot, "luts");
                if (Directory.Exists(oldLuts))
                    foreach (var f in Directory.GetFiles(oldLuts, "*.cube"))
                        File.Copy(f, Path.Combine(Luts, Path.GetFileName(f)), false);
            }
            catch { /* reprise impossible : l'application démarre avec des réglages neufs */ }
        }

        /// <summary>Écriture atomique (fichier temporaire puis remplacement) pour ne jamais corrompre les réglages.</summary>
        public static void WriteAtomic(string path, string content)
        {
            Ensure();
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, content);
            File.Move(tmp, path, true);
        }
    }
}
