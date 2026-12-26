using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Named parts every tank model must provide, placeholder and detailed alike.</summary>
    public sealed class TankSockets : MonoBehaviour
    {
        public Transform Turret, Gun, Muzzle, CoaxMuzzle, Periscope, CameraTarget;
        public Transform[] WheelsLeft, WheelsRight;
    }
}
