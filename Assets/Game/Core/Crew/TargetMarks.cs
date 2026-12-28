using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    /// <summary>Targets the player marked. The one chosen last is the first choice of the gunner.</summary>
    public sealed class TargetMarks
    {
        readonly List<int> _ids = new();

        public int? Last => _ids.Count > 0 ? _ids[^1] : null;
        public event Action<int> Unmarked;

        public bool IsMarked(int id) => _ids.Contains(id);

        /// <summary>An older mark becomes the first choice, the first choice is unmarked.</summary>
        public void Toggle(int id)
        {
            if (Last == id)
            {
                Remove(id);
                return;
            }
            _ids.Remove(id);
            _ids.Add(id);
        }

        public void Remove(int id)
        {
            if (_ids.Remove(id)) Unmarked?.Invoke(id);
        }
    }
}
