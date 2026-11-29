using System;
using System.Text;
using Microsoft.Win32;

namespace TacticalColor.Services
{
    /// <summary>Lit le nom commercial de l'écran dans l'EDID stocké par Windows (registre, lecture seule).</summary>
    internal static class EdidReader
    {
        public static (string? hwId, string? name) Read(string monitorDeviceId)
        {
            // Ex. MONITOR\MSI3CB6\{4d36e96e-e325-11ce-bfc1-08002be10318}\0005
            try
            {
                var parts = monitorDeviceId.Split('\\');
                if (parts.Length < 4) return (null, null);
                string hw = parts[1];
                string driver = parts[2] + "\\" + parts[3];
                using var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + hw);
                if (root == null) return (hw, null);
                foreach (var inst in root.GetSubKeyNames())
                {
                    using var k = root.OpenSubKey(inst);
                    var drv = k?.GetValue("Driver") as string;
                    if (!string.Equals(drv, driver, StringComparison.OrdinalIgnoreCase)) continue;
                    using var dp = k!.OpenSubKey("Device Parameters");
                    if (dp?.GetValue("EDID") is byte[] edid) return (hw, ParseName(edid));
                }
                return (hw, null);
            }
            catch { return (null, null); }
        }

        static string? ParseName(byte[] e)
        {
            if (e.Length < 128) return null;
            foreach (int o in new[] { 54, 72, 90, 108 })
            {
                if (e[o] == 0 && e[o + 1] == 0 && e[o + 2] == 0 && e[o + 3] == 0xFC)
                {
                    var s = Encoding.ASCII.GetString(e, o + 5, 13);
                    int nl = s.IndexOf('\n');
                    if (nl >= 0) s = s.Substring(0, nl);
                    s = s.Trim();
                    return s.Length > 0 ? s : null;
                }
            }
            return null;
        }
    }
}
