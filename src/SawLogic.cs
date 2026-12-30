using System;
using UnityEngine;

namespace MaterialAutomation
{
    public static class SawLogic
    {
        public const float Reach = 2.5f;
        public const float LookAhead = 0.3f;

        /// <summary>
        /// True when a tree stands within reach of the blade, or will within the next moment at this speed.
        /// Trees are tall, so height along the trunk is measured apart from the distance to it.
        /// </summary>
        public static bool Touches(Vector3 blade, Vector3 velocity, Vector3 up, Vector3 treeBase)
        {
            Vector3 offset = blade - treeBase;
            float along = Vector3.Dot(offset, up);
            if (along < -3f || along > 15f) return false;
            Vector3 flat = offset - up * along;
            Vector3 travel = velocity * LookAhead;
            travel -= up * Vector3.Dot(travel, up);
            float length = travel.sqrMagnitude;
            // Closest the blade gets to the trunk along its path.
            float t = length < 0.0001f ? 0f : Math.Max(0f, Math.Min(1f, -Vector3.Dot(flat, travel) / length));
            return (flat + travel * t).sqrMagnitude <= Reach * Reach;
        }
    }
}
