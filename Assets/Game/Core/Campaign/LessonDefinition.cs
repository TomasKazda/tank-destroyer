using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum LessonKind { Drive, Shoot, Scout, UnderFire }

    /// <summary>Where one lesson takes place and what it pays. Its steps are in the game code. Texts: TextKey + ".title", ".role", ".short" and one for each step.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Lesson")]
    public sealed class LessonDefinition : ScriptableObject
    {
        public string TextKey;
        public LessonKind Kind;
        [Tooltip("Paid once")] public int Reward = 100;
        public Vector3 PlayerStart;
        public float PlayerYaw;
        [Tooltip("Gates, targets and the like, their order belongs to the lesson")] public Vector3[] Places = Array.Empty<Vector3>();
    }
}
