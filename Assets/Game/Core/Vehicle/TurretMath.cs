using UnityEngine;

namespace TankDestroyer.Core
{
    public static class TurretMath
    {
        /// <summary>Turns towards the target the short way round and never past it.</summary>
        public static float StepAngle(float current, float target, float degPerSec, float dt) =>
            Mathf.MoveTowardsAngle(current, target, degPerSec * dt);

        public static float ClampElevation(float deg, VehicleSpec spec) => Mathf.Clamp(deg, spec.GunMinDeg, spec.GunMaxDeg);

        /// <summary>How much higher to aim so the shell falls onto the target.</summary>
        public static float DropCompensationDeg(float distance, float muzzleSpeed) =>
            .5f * Mathf.Asin(Mathf.Clamp01(9.81f * distance / (muzzleSpeed * muzzleSpeed))) * Mathf.Rad2Deg;
    }
}
