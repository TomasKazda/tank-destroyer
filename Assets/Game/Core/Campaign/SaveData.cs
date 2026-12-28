using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>The whole progress as it is written to the disk.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int Current = 1;

        public int Version;
        public int Money;
        public string[] Done = Array.Empty<string>();
        /// <summary>Paid lessons; missing in saves from before them.</summary>
        public string[] Lessons = Array.Empty<string>();
        public GarageData Garage = new();
        public VehicleCondition Tank;
        /// <summary>The last mission, empty before the first one.</summary>
        public string LastMission = "";
        public Difficulty LastDifficulty;
        public MissionEnd LastEnd;
        public int LastReward, LastKnocked, LastEnemies, LastHits, LastShots;
        public float LastSeconds;
        /// <summary>The mission being played, empty at the base.</summary>
        public string Running = "";
        public Difficulty RunningDifficulty;

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <returns>Null when the text is not a complete save. A newer version comes back as it is, only its number is certain.</returns>
        public static SaveData Parse(string json)
        {
            SaveData data;
            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
            if (data == null || data.Version < 1) return null;
            return data.Version > Current || data.Whole ? data : null;
        }

        bool Whole => Money >= 0 && Done != null && Garage is { Build: not null } && Tank != null
                      && Sized(Garage.Materials, Enum.GetValues(typeof(ArmorMaterial)).Length) && Sized(Garage.Training, Enum.GetValues(typeof(CrewRole)).Length)
                      && Sized(Garage.Thickness, CombatRules.Zones) && Sized(Garage.Era, CombatRules.Zones) && Sized(Garage.Slats, CombatRules.Zones)
                      && Sized(Garage.Build.Thickness, CombatRules.Zones) && Sized(Garage.Build.Era, CombatRules.Zones) && Sized(Garage.Build.Slats, CombatRules.Zones)
                      && Garage.Level is >= 1 and <= GarageRules.TopLevel && Garage.HighestLevel >= Garage.Level && Garage.HighestLevel <= GarageRules.TopLevel
                      && Array.TrueForAll(Garage.Thickness, t => t is >= 1 and <= GarageRules.TopThickness) && Array.TrueForAll(Garage.Training, t => t is >= 1 and <= GarageRules.TopTraining)
                      && Known(Garage.Build.Material) && Known(LastDifficulty) && Known(LastEnd) && Known(RunningDifficulty) && Array.TrueForAll(Tank.Parts ?? Array.Empty<PartStatus>(), p => Known(p))
                      && Sized(Tank.Zones, CombatRules.Zones) && Sized(Tank.Parts, Enum.GetValues(typeof(VehiclePart)).Length) && Sized(Tank.Ammo, Enum.GetValues(typeof(AmmoType)).Length);

        static bool Known<T>(T value) where T : Enum => Enum.IsDefined(typeof(T), value);
        static bool Sized(Array array, int length) => array != null && array.Length == length;
    }
}
