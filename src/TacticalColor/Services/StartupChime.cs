using System;
using System.IO;
using System.Media;
using System.Text;

namespace TacticalColor.Services
{
    /// <summary>
    /// Petit son joué au démarrage. Il est synthétisé en mémoire : aucun fichier audio n'est
    /// embarqué dans l'application et rien n'est écrit sur le disque.
    /// </summary>
    public static class StartupChime
    {
        const int Rate = 44100;
        static SoundPlayer? _player;

        public static void Play()
        {
            try
            {
                _player?.Dispose();
                _player = new SoundPlayer(new MemoryStream(BuildWav()));
                _player.Load();
                _player.Play();
            }
            catch { /* carte son absente ou occupée : sans conséquence pour l'application */ }
        }

        /// <summary>Deux notes brèves et douces, environ 280 ms au total.</summary>
        static byte[] BuildWav()
        {
            var notes = new (double Freq, double Start, double Len)[]
            {
                (880.0, 0.00, 0.11),
                (1318.5, 0.09, 0.17),
            };
            int total = (int)(0.30 * Rate);
            var samples = new short[total];

            foreach (var n in notes)
            {
                int s0 = (int)(n.Start * Rate), len = (int)(n.Len * Rate);
                for (int i = 0; i < len && s0 + i < total; i++)
                {
                    double t = i / (double)len;
                    double env = Math.Sin(Math.PI * t) * Math.Exp(-2.0 * t);  // attaque et extinction douces
                    double v = Math.Sin(2 * Math.PI * n.Freq * i / Rate) * env * 0.20;
                    int acc = samples[s0 + i] + (int)(v * short.MaxValue);
                    samples[s0 + i] = (short)Math.Clamp(acc, short.MinValue, short.MaxValue);
                }
            }

            var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms, Encoding.ASCII, true))
            {
                int dataLen = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' });
                w.Write(36 + dataLen);
                w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' });
                w.Write(16);                    // taille du bloc fmt
                w.Write((short)1);              // PCM
                w.Write((short)1);              // mono
                w.Write(Rate);
                w.Write(Rate * 2);              // octets par seconde
                w.Write((short)2);              // alignement de bloc
                w.Write((short)16);             // bits par échantillon
                w.Write(new[] { 'd', 'a', 't', 'a' });
                w.Write(dataLen);
                foreach (var s in samples) w.Write(s);
            }
            return ms.ToArray();
        }
    }
}
