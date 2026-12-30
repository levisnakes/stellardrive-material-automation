using System;
using System.Collections.Generic;

namespace MaterialAutomation
{
    /// <summary>Follows pipes from part to part. No game types here, so the tests can run it outside the game.</summary>
    public static class Chain
    {
        /// <summary>
        /// Lists every part on the starting pipes, then every part on the pipes leaving those parts, and so on.
        /// Nearest parts come first. Each part and pipe is visited once, so a loop of pipes is safe.
        /// </summary>
        public static List<TPart> Follow<TPipe, TPart>(IEnumerable<TPipe> start, Func<TPipe, IEnumerable<TPart>> partsOn, Func<TPart, IEnumerable<TPipe>> pipesFrom)
        {
            var found = new List<TPart>();
            var seenParts = new HashSet<TPart>();
            var seenPipes = new HashSet<TPipe>();
            var waiting = new Queue<TPipe>();
            foreach (TPipe pipe in start) if (seenPipes.Add(pipe)) waiting.Enqueue(pipe);
            while (waiting.Count > 0)
            {
                foreach (TPart part in partsOn(waiting.Dequeue()))
                {
                    if (!seenParts.Add(part)) continue;
                    found.Add(part);
                    foreach (TPipe pipe in pipesFrom(part)) if (seenPipes.Add(pipe)) waiting.Enqueue(pipe);
                }
            }
            return found;
        }
    }
}
