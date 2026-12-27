namespace TankDestroyer.Core
{
    public enum EnemyState { Patrol, Aim, Fire, Search, Retreat, Out }

    public struct EnemyView
    {
        public bool SeesPlayer, ToldAboutPlayer, WeaponWorks, CanMove, Out;
        public float SecondsAiming, SecondsSinceSeen;
    }

    /// <summary>What an enemy does next. It never fires at something it does not see itself.</summary>
    public static class EnemyBrain
    {
        const float SearchSeconds = 15;

        public static EnemyState Next(EnemyState now, in EnemyView view, EnemySpec spec)
        {
            if (now == EnemyState.Out || view.Out || !view.WeaponWorks && !view.CanMove) return EnemyState.Out;
            if (!view.WeaponWorks) return EnemyState.Retreat;
            if (view.SeesPlayer) return view.SecondsAiming >= spec.AimSeconds ? EnemyState.Fire : EnemyState.Aim;
            return view.ToldAboutPlayer || view.SecondsSinceSeen <= SearchSeconds ? EnemyState.Search : EnemyState.Patrol;
        }
    }
}
