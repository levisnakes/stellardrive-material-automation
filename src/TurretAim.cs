using System;

namespace MaterialAutomation
{
    /// <summary>Where the turret points, in degrees. No game types here, so the tests can run it outside the game.</summary>
    public struct TurretAim
    {
        /// <summary>Degrees around the base. 0 is the part's forward (+Z), 90 is its right (+X).</summary>
        public float Yaw;
        /// <summary>Degrees above the base.</summary>
        public float Pitch;

        /// <summary>The lowest and highest the gun can point.</summary>
        public const float MinPitch = -35f, MaxPitch = 88f;

        /// <summary>Angles that point at a spot measured from the gun's hinge. False when the gun cannot reach that low.</summary>
        public static bool TryAt(float x, float y, float z, out TurretAim aim)
        {
            double flat = Math.Sqrt(x * x + z * z);
            aim = new TurretAim { Yaw = (float)(Math.Atan2(x, z) * 180 / Math.PI), Pitch = (float)(Math.Atan2(y, flat) * 180 / Math.PI) };
            if (aim.Pitch < MinPitch) return false;
            aim.Pitch = Math.Min(aim.Pitch, MaxPitch);
            return true;
        }

        /// <summary>Turns towards a target the short way round.</summary>
        public TurretAim Towards(TurretAim target, float degrees)
            => new TurretAim { Yaw = Wrap(Yaw + Clamp(Wrap(target.Yaw - Yaw), degrees)), Pitch = Pitch + Clamp(target.Pitch - Pitch, degrees) };

        public bool IsOn(TurretAim target, float tolerance)
            => Math.Abs(Wrap(target.Yaw - Yaw)) <= tolerance && Math.Abs(target.Pitch - Pitch) <= tolerance;

        /// <summary>How far the gun has to turn, so the turret can take the quickest rock first.</summary>
        public float TurnTo(TurretAim target) => Math.Max(Math.Abs(Wrap(target.Yaw - Yaw)), Math.Abs(target.Pitch - Pitch));

        private static float Clamp(float value, float limit) => Math.Max(-limit, Math.Min(limit, value));

        public static float Wrap(float degrees)
        {
            degrees %= 360f;
            return degrees > 180f ? degrees - 360f : degrees <= -180f ? degrees + 360f : degrees;
        }
    }
}
