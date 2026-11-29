using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TacticalColor.Core;

namespace TacticalColor.Services
{
    /// <summary>Bibliothèque locale de LUT .cube (%APPDATA%\TacticalColor\luts).</summary>
    public sealed class LutLibrary
    {
        readonly Dictionary<string, CubeLut> _cache = new(StringComparer.OrdinalIgnoreCase);

        public IEnumerable<string> List()
        {
            AppPaths.Ensure();
            return Directory.GetFiles(AppPaths.Luts, "*.cube").Select(Path.GetFileName).OrderBy(n => n)!;
        }

        public string PathOf(string file) => Path.Combine(AppPaths.Luts, file);

        /// <summary>Valide puis copie un .cube externe dans la bibliothèque. Lève FormatException si invalide.</summary>
        public string Import(string sourcePath)
        {
            var lut = CubeLut.Load(sourcePath); // validation
            AppPaths.Ensure();
            string baseName = Path.GetFileNameWithoutExtension(sourcePath);
            return Store(lut, baseName);
        }

        public string Store(CubeLut lut, string baseName)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) baseName = baseName.Replace(c, '_');
            string name = baseName + ".cube";
            for (int i = 2; File.Exists(PathOf(name)); i++) name = $"{baseName} ({i}).cube";
            lut.Save(PathOf(name));
            return name;
        }

        public CubeLut? Get(string? file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (_cache.TryGetValue(file, out var l)) return l;
            try { l = CubeLut.Load(PathOf(file)); _cache[file] = l; return l; }
            catch { return null; }
        }

        public void Delete(string file)
        {
            _cache.Remove(file);
            try { File.Delete(PathOf(file)); } catch { }
        }
    }
}
