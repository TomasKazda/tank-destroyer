using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>
    /// The turret turns in the steps of physics, 50 in a second. A faster screen sees it in between, just as it sees the hull.
    /// Before the next step everything is back where physics left it.
    /// </summary>
    [DefaultExecutionOrder(-500), RequireComponent(typeof(TankTurret))]
    public sealed class TurretSmoothing : MonoBehaviour
    {
        TankTurret _turret;

        void Awake() => _turret = GetComponent<TankTurret>();

        void FixedUpdate()
        {
            if (_turret.isActiveAndEnabled) _turret.Pose(1);
        }

        void Update()
        {
            if (_turret.isActiveAndEnabled) _turret.Pose(Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime));
        }
    }
}
