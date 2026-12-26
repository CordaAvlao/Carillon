using System;
using System.Collections.Generic;
using System.IO;

namespace AlarmTray.MAUI.Helpers
{
    public enum SoundType
    {
        StandardBeep,
        CasioChime,
        Siren,
        DigitalAlarm,
        Bell,
        Echo,
        DingDong,
        Westminster,
        Gong,
        Cristal,
        Goutte,
        Coucou
    }

    public static class SoundHelper
    {
        public static string GetSoundPath(SoundType type)
        {
            // On Android, we should use internal storage or resources.
            // For MAUI, we'll target FileSystem.AppDataDirectory.
            string folder = Path.Combine(FileSystem.AppDataDirectory, "Sounds");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            
            return Path.Combine(folder, type.ToString() + ".wav");
        }

        public static string GetCustomPath(string file)
        {
            string folder = Path.Combine(FileSystem.AppDataDirectory, "Custom");
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, file);
        }

        // Fichier choisi s'il existe encore, sinon le son fourni
        public static string GetPath(SoundType type, string custom)
        {
            if (!string.IsNullOrEmpty(custom) && File.Exists(GetCustomPath(custom))) return GetCustomPath(custom);
            return GetSoundPath(type);
        }

        public static void DeleteUnusedCustomSounds(IEnumerable<string> used)
        {

            var keep = new HashSet<string>(used.Where(u => !string.IsNullOrEmpty(u)));
            foreach (var path in Directory.GetFiles(Path.GetDirectoryName(GetCustomPath("x"))))
                if (!keep.Contains(Path.GetFileName(path))) File.Delete(path);
        }

        public static async Task EnsureSoundsGeneratedAsync()
        {
            foreach (SoundType type in Enum.GetValues(typeof(SoundType)))
            {
                string path = GetSoundPath(type);
                if (!File.Exists(path))
                {
                    GenerateWav(path, type);
                }
            }
        }

        private static void GenerateWav(string filePath, SoundType type)
        {
            int sampleRate = 44100;
            short channels = 1;
            short bitsPerSample = 16;
            
            List<short> samples = new List<short>();

            AddExtraSound(samples, type, sampleRate);

            switch (type)
            {
                case SoundType.StandardBeep:
                    AddTone(samples, 1000, 1.0, sampleRate);
                    break;
                    
                case SoundType.CasioChime:
                    AddTone(samples, 2000, 0.08, sampleRate);
                    AddSilence(samples, 0.05, sampleRate);
                    AddTone(samples, 2000, 0.08, sampleRate);
                    break;

                case SoundType.Siren:
                    AddSweep(samples, 400, 1500, 1.0, sampleRate);
                    AddSweep(samples, 1500, 400, 1.0, sampleRate);
                    break;

                case SoundType.DigitalAlarm:
                    for (int i = 0; i < 4; i++)
                    {
                        AddTone(samples, 1500, 0.1, sampleRate);
                        AddSilence(samples, 0.1, sampleRate);
                    }
                    break;

                case SoundType.Bell:
                    AddBell(samples, 1200, 2.0, sampleRate);
                    break;

                case SoundType.Echo:
                    for (int i = 0; i < 5; i++)
                    {
                        double volScale = 1.0 - (i * 0.2);
                        AddTone(samples, 1000, 0.1, sampleRate, volScale);
                        AddSilence(samples, 0.3, sampleRate);
                    }
                    break;
            }

            using (var fs = new FileStream(filePath, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                int dataLength = samples.Count * bitsPerSample / 8;

                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataLength);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });

                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16); 
                bw.Write((short)1); 
                bw.Write(channels);
                bw.Write(sampleRate);
                bw.Write(sampleRate * channels * bitsPerSample / 8); 
                bw.Write((short)(channels * bitsPerSample / 8)); 
                bw.Write(bitsPerSample);

                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataLength);

                foreach (var sample in samples)
                {
                    bw.Write(sample);
                }
            }
        }

        private static void AddExtraSound(List<short> s, SoundType type, int rate)
        {
            double[] soft = { 1, 1, 2, 0.4, 3, 0.15 };
            switch (type)
            {
                case SoundType.DingDong:
                    AddNote(s, 659.25, 0.6, 3, soft, rate);
                    AddNote(s, 523.25, 1.4, 2.5, soft, rate);
                    break;

                case SoundType.Westminster:
                    AddNote(s, 830.61, 0.55, 2.5, soft, rate);
                    AddNote(s, 739.99, 0.55, 2.5, soft, rate);
                    AddNote(s, 659.25, 0.55, 2.5, soft, rate);
                    AddNote(s, 493.88, 1.5, 2, soft, rate);
                    break;
                case SoundType.Gong:
                    AddNote(s, 180, 3.5, 1.2, new double[] { 1, 1, 2.01, 0.6, 2.76, 0.4, 3.9, 0.25 }, rate);
                    break;
                case SoundType.Cristal:
                    AddNote(s, 2093, 1.4, 3.5, new double[] { 1, 1, 2.76, 0.3 }, rate);
                    break;
                case SoundType.Goutte:
                    double phase = 0;
                    int count = (int)(rate * 0.18);
                    for (int i = 0; i < count; i++)

                    {
                        double x = (double)i / count;
                        phase += 2 * Math.PI * (500 + 1300 * x * x) / rate;
                        s.Add((short)(16000 * Math.Sin(Math.PI * x) * Math.Sin(phase)));
                    }
                    break;
                case SoundType.Coucou:
                    for (int i = 0; i < 2; i++)
                    {
                        AddNote(s, 698.46, 0.22, 4, soft, rate);
                        AddSilence(s, 0.08, rate);
                        AddNote(s, 554.37, 0.45, 4, soft, rate);
                        AddSilence(s, 0.35, rate);
                    }
                    break;
            }

        }

        // Note percussive : partials = couples (rapport de frequence, amplitude)
        private static void AddNote(List<short> s, double freq, double duration, double decay, double[] partials, int rate)
        {
            double total = 0;
            for (int p = 1; p < partials.Length; p += 2) total += partials[p];
            int count = (int)(rate * duration);
            for (int i = 0; i < count; i++)
            {
                double t = (double)i / rate;
                double env = Math.Min(1, t / 0.005) * Math.Min(1, (duration - t) / 0.02) * Math.Exp(-decay * t);
                double v = 0;
                for (int p = 0; p < partials.Length; p += 2) v += partials[p + 1] * Math.Sin(2 * Math.PI * freq * partials[p] * t);
                s.Add((short)(20000 * env * v / total));
            }

        }

        private static void AddTone(List<short> samples, double frequency, double durationSeconds, int sampleRate, double volumeScale = 1.0)
        {
            int samplesCount = (int)(sampleRate * durationSeconds);
            double amplitude = 16000 * volumeScale;

            for (int i = 0; i < samplesCount; i++)
            {
                double time = (double)i / sampleRate;
                short sample = (short)(amplitude * Math.Sin(2 * Math.PI * frequency * time));
                samples.Add(sample);
            }
        }

        private static void AddBell(List<short> samples, double frequency, double durationSeconds, int sampleRate)
        {
            int samplesCount = (int)(sampleRate * durationSeconds);
            double amplitude = 16000;

            for (int i = 0; i < samplesCount; i++)
            {
                double time = (double)i / sampleRate;
                // Decay envelope
                double envelope = Math.Exp(-3.0 * time / durationSeconds);
                
                // Add harmonics for a more bell-like sound
                double signal = Math.Sin(2 * Math.PI * frequency * time) 
                              + 0.5 * Math.Sin(2 * Math.PI * frequency * 2.0 * time)
                              + 0.25 * Math.Sin(2 * Math.PI * frequency * 3.0 * time);
                
                short sample = (short)(amplitude * envelope * (signal / 1.75));
                samples.Add(sample);
            }
        }

        private static void AddSilence(List<short> samples, double durationSeconds, int sampleRate)
        {
            int samplesCount = (int)(sampleRate * durationSeconds);
            for (int i = 0; i < samplesCount; i++)
            {
                samples.Add(0);
            }
        }

        private static void AddSweep(List<short> samples, double startFreq, double endFreq, double durationSeconds, int sampleRate)
        {
            int samplesCount = (int)(sampleRate * durationSeconds);
            double amplitude = 16000;

            for (int i = 0; i < samplesCount; i++)
            {
                double time = (double)i / sampleRate;
                double currentFreq = startFreq + (endFreq - startFreq) * ((double)i / samplesCount);
                short sample = (short)(amplitude * Math.Sin(2 * Math.PI * currentFreq * time));
                samples.Add(sample);
            }
        }
    }
}
