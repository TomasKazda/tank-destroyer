using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    /// <summary>Targets the player marked, in the order they were marked.</summary>
    public sealed class TargetMarks
    {
        readonly List<int> _ids = new();

        public int? Last => _ids.Count > 0 ? _ids[^1] : null;
        public event Action<int> Unmarked;

        public bool IsMarked(int id) => _ids.Contains(id);

        public void Toggle(int id)
        {
            if (IsMarked(id)) Remove(id);
            else _ids.Add(id);
        }

        public void Remove(int id)
        {
            if (_ids.Remove(id)) Unmarked?.Invoke(id);
        }
    }
}
