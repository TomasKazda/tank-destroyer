using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TankDestroyer.Game
{
    /// <summary>Gives the player the chosen armor when the battle starts, and starts a new one.</summary>
    [DefaultExecutionOrder(100)] // after the vehicle has put on its default armor
    public sealed class BattleSetup : MonoBehaviour
    {
        /// <summary>Survives the restart of the scene.</summary>
        public static int Selected;

        public BuildPreset[] Presets;
        public VehicleHealth Player;

        void Awake()
        {
            Selected = Mathf.Clamp(Selected, 0, Presets.Length - 1);
            Player.Equip(Presets[Selected].Build.Copy());
        }

        public void Choose(int step) => Selected = (Selected + step + Presets.Length) % Presets.Length;

        public void Restart()
        {
            var scene = gameObject.scene;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single)); // need not be in the build list
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
