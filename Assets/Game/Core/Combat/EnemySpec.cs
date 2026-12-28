using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Patrol: along its path, stops to shoot. KeepDistance: circles the player. ShootAndMove: from post to post. Fixed: a building.
    /// Advance: to the end of its path, stops for a few shots on the way.
    /// Flee: unarmed, along its path and nothing else.</summary>
    public enum EnemyStyle { Patrol, KeepDistance, ShootAndMove, Fixed, Advance, Flee }

    /// <summary>How one kind of enemy behaves. Its armor, gun and engine are on the prefab like the player's.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Enemy Spec")]
    public sealed class EnemySpec : ScriptableObject
    {
        public TargetKind Kind;
        public EnemyStyle Style;
        public bool UsesMachineGun, SharesContacts;
        public float AimSeconds = 3, SpotRange = 500, SpreadFactor = 2;
        [Tooltip("Metres, KeepDistance only")] public float PreferredDistance = 250;
        [Tooltip("Shares of the top speed")] public float PatrolSpeed = .4f, FightSpeed = .8f;
        [Tooltip("ShootAndMove only")] public int ShotsPerPost = 2;
    }
}
