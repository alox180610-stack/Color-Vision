using System;
using System.IO;

namespace TacticalColor.Services
{
    internal static class AppPaths
    {
        public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TacticalColor");
        public static string Luts => Path.Combine(Root, "luts");
        public static string State => Path.Combine(Root, "state.json");
        public static string Profiles => Path.Combine(Root, "profiles.json");
        public static string DirtyFlag => Path.Combine(Root, "running.flag");

        public static void Ensure() { Directory.CreateDirectory(Root); Directory.CreateDirectory(Luts); }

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
