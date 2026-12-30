using System;
using System.Collections.Generic;

namespace MaterialAutomation
{
    /// <summary>Adds up what one machine has really made and used. No game types here, so the tests can run it outside the game.</summary>
    public sealed class Ledger
    {
        public readonly Dictionary<uint, double> MadeTotals = new Dictionary<uint, double>();
        public readonly Dictionary<uint, double> UsedTotals = new Dictionary<uint, double>();
        /// <summary>Goes up with every entry, so readers can skip machines that did nothing.</summary>
        public int Version;

        public void Made(uint id, double amount) => Add(MadeTotals, id, amount);
        public void Used(uint id, double amount) => Add(UsedTotals, id, amount);

        private void Add(Dictionary<uint, double> totals, uint id, double amount)
        {
            if (id == 0 || amount <= 0.0) return;
            totals.TryGetValue(id, out double now);
            totals[id] = now + amount;
            Version++;
        }
    }

    /// <summary>The last fifteen minutes of one material: made, used and stored, one point every five seconds. Never grows.</summary>
    public sealed class History
    {
        public const int Points = 180;
        public const float Step = 5f;
        private readonly float[] _made = new float[Points], _used = new float[Points], _stock = new float[Points];
        private int _next;
        public int Count { get; private set; }

        public void Add(float made, float used, float stock)
        {
            _made[_next] = made;
            _used[_next] = used;
            _stock[_next] = stock;
            _next = (_next + 1) % Points;
            Count = Math.Min(Points, Count + 1);
        }

        private static float At(float[] ring, int next, int back) => ring[((next - 1 - back) % Points + Points) % Points];
        /// <summary>How much was made in one step, where 0 is the latest.</summary>
        public float Made(int back) => At(_made, _next, back);
        public float Used(int back) => At(_used, _next, back);
        public float Stock(int back) => At(_stock, _next, back);

        /// <summary>Per minute, over the last so many steps that there are.</summary>
        public float MadeRate(int steps) => Rate(_made, steps);
        public float UsedRate(int steps) => Rate(_used, steps);

        private float Rate(float[] ring, int steps)
        {
            steps = Math.Min(steps, Count);
            if (steps <= 0) return 0f;
            float sum = 0f;
            for (int i = 0; i < steps; i++) sum += At(ring, _next, i);
            return sum * 60f / (steps * Step);
        }

        /// <summary>Minutes until there is none left, or -1 when it is not running out.</summary>
        public static float MinutesLeft(float stock, float made, float used) => used - made <= 0.01f ? -1f : stock / (used - made);
    }
}
