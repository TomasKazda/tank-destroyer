using System.Collections.Generic;

namespace TankDestroyer.Core
{
    /// <summary>Marked targets the navigator has kept in the middle of the periscope long enough for the gunner to profit.</summary>
    public sealed class PreciseAim
    {
        public const float HoldSeconds = 1.5f, LastsSeconds = 20;
        const float Rounding = 1e-3f;

        readonly Dictionary<int, float> _left = new();
        readonly List<int> _ids = new();
        int? _held;
        float _heldFor;

        /// <summary>The target that got it last and still has it.</summary>
        public int? Last { get; private set; }

        public bool Has(int id) => _left.ContainsKey(id);
        public float SecondsLeft(int id) => _left.TryGetValue(id, out var left) ? left : 0;

        public void Tick(float dt, int? targetInCentre)
        {
            _ids.Clear();
            _ids.AddRange(_left.Keys);
            foreach (var id in _ids)
                if (id != targetInCentre && (_left[id] -= dt) <= 0) Forget(id);

            _heldFor = targetInCentre != null && targetInCentre == _held ? _heldFor + dt : targetInCentre != null ? dt : 0;
            _held = targetInCentre;
            if (targetInCentre is not { } target || !Has(target) && _heldFor < HoldSeconds - Rounding) return;
            _left[target] = LastsSeconds;
            Last = target;
        }

        public void Forget(int id)
        {
            _left.Remove(id);
            if (Last != id) return;
            Last = null;
            foreach (var other in _left.Keys)
                if (Last is not { } best || _left[other] > _left[best]) Last = other;
        }
    }
}
