using System;
using UnityEngine;

namespace MaterialAutomation
{
    public static class CutLogic
    {
        public const float LookAhead = 0.3f;

        /// <summary>
        /// True when a target stands within reach of the tip, or will within the next moment at this speed.
        /// Height above the foot of the target is measured apart from the distance to it, because trees are tall.
        /// Where there is no up (zero), only the distance counts.
        /// </summary>
        public static bool Touches(Vector3 tip, Vector3 velocity, Vector3 up, Vector3 foot, float reach, float maxHeight)
        {
            Vector3 offset = tip - foot;
            float along = Vector3.Dot(offset, up);
            if (along < -3f || along > maxHeight) return false;
            Vector3 flat = offset - up * along;
            Vector3 travel = velocity * LookAhead;
            travel -= up * Vector3.Dot(travel, up);
            float length = travel.sqrMagnitude;
            // Closest the tip gets to the target along its path.
            float t = length < 0.0001f ? 0f : Math.Max(0f, Math.Min(1f, -Vector3.Dot(flat, travel) / length));
            return (flat + travel * t).sqrMagnitude <= reach * reach;
        }
    }
}
