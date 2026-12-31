using System;

namespace MaterialAutomation
{
    /// <summary>A quiet wood fire: a low rumble, a little breath and small crackles. The game has no such sound of its own.</summary>
    public static class FireNoise
    {
        public const int Rate = 24000, Seconds = 9;

        /// <summary>Always the same sound. Its end runs into its beginning, so it can go round without a click.</summary>
        public static short[] Make()
        {
            const int length = Rate * Seconds, blend = Rate;
            var random = new System.Random(7);
            double Noise() => random.NextDouble() * 2 - 1;

            var bed = new double[length + blend];
            double low = 0, lower = 0, soft = 0, softer = 0, sway = 0, deep = 0, deeper = 0;
            for (int i = 0; i < bed.Length; i++)
            {
                double noise = Noise();
                low += 0.035 * (noise - low);
                lower += 0.035 * (low - lower);
                soft += 0.22 * (noise - soft);
                softer += 0.05 * (soft - softer);
                sway += 0.0006 * (Noise() - sway);
                double breath = Math.Max(0.55, Math.Min(1.45, 1 + sway * 30));
                // The deepest part is taken out twice, or it would hum instead of burn.
                deep += 0.028 * (lower - deep);
                double rumble = lower - deep;
                deeper += 0.028 * (rumble - deeper);
                bed[i] = ((rumble - deeper) * 1.5 + (soft - softer) * 0.11) * breath;
            }
            var sound = new double[length];
            for (int i = 0; i < length; i++) sound[i] = bed[i];
            for (int i = 0; i < blend; i++)
            {
                double t = i / (double)blend;
                sound[i] = bed[i] * Math.Sqrt(t) + bed[length + i] * Math.Sqrt(1 - t);
            }

            // Crackles come in small bunches, most of them faint. One near the end carries on at the beginning.
            double at = 0;
            while (true)
            {
                at += -Math.Log(1 - random.NextDouble()) * 0.55;
                if (at >= Seconds) break;
                int bunch = 1 + random.Next(4);
                double when = at;
                for (int c = 0; c < bunch; c++)
                {
                    double loud = 0.05 + 0.3 * Math.Pow(random.NextDouble(), 3), last = 0.002 + 0.006 * random.NextDouble();
                    double pitch = 900 + 1600 * random.NextDouble(), smooth = 0;
                    int start = (int)(when * Rate), samples = (int)(last * 6 * Rate);
                    for (int i = 0; i < samples; i++)
                    {
                        double s = i / (double)Rate, rise = Math.Min(1, s / 0.0006);
                        smooth += 0.4 * (Noise() - smooth);
                        sound[(start + i) % length] += loud * rise * Math.Exp(-s / last) * (0.6 * Math.Sin(2 * Math.PI * pitch * s) + smooth);
                    }
                    when += 0.02 + 0.09 * random.NextDouble();
                }
            }

            var result = new short[length];
            for (int i = 0; i < length; i++) result[i] = (short)(Math.Tanh(sound[i] * 2.2) * 0.8 * short.MaxValue);
            return result;
        }
    }
}
