using System;
using UnityEngine;

namespace TankDestroyer.Game
{
    public enum SoundGroup { Battle, Surroundings, Signals }

    /// <summary>All sounds of the game under their names. Several clips under one name take turns.</summary>
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string Key;
            public SoundGroup Group;
            public float Volume = 1;
            [Tooltip("Metres to which it is at full volume, and where it cannot be heard")] public float Near = 8, Far = 900;
            public AudioClip[] Clips;
        }

        public Entry[] Entries = Array.Empty<Entry>();

        public Entry this[string key] => Array.Find(Entries, e => e.Key == key);
    }
}
