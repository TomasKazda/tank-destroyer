using System.Collections.Generic;
using System.Linq;
using System.Text;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Thousands of random campaigns of three kinds of players, to see whether money grows neither too fast nor too slowly.
/// Chances to win are guesses based on AgentScripts/measure.sh, a better vehicle raises them.
/// </summary>
public static class SimulateCampaign
{
    const int Players = 7000, MostMissions = 60;
    static readonly int[] Stock = { 30, 8, 8, 1500, 0 };

    /// <param name="win">Chance on easy, medium and hard with the basic tank.</param>
    static string Kind(string name, float[] win, bool keepsReserve, EconomyRules economy, GarageRules prices, CombatRules combat, MissionDefinition[] missions)
    {
        var random = new Random(11);
        var toLevel = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        int downgrades = 0, stuck = 0, all = 0, emergency = 0;
        var missionsPlayed = new List<int>();
        var money = new List<int>();
        for (var player = 0; player < Players; player++)
        {
            var state = new CampaignState(economy, Stock, prices, combat);
            state.SkipLessons(new[] { ("lessons", 400) }); // played or skipped, the money is the same
            var reached = 1;
            var played = 0;
            for (; played < MostMissions && missions.Any(m => !state.IsDone(m, Difficulty.Hard)); played++)
            {
                var open = missions.SelectMany(m => new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard }.Select(d => (m, d))).Where(t => state.IsUnlocked(t.m, t.d) && !state.IsDone(t.m, t.d)).OrderBy(t => t.d).ToArray();
                var (mission, difficulty) = open[random.Next(open.Length > 1 ? 2 : 1)];
                var better = .07f * (state.Garage.Level - 1) + .04f * state.Garage.Data.Training.Sum(t => t - 1) + .03f * state.Garage.Data.Build.Thickness.Sum(t => t - 1);
                var success = random.NextDouble() < Mathf.Min(.97f, win[(int)difficulty] + better);
                state.Begin(mission, difficulty);
                state.Finish(new MissionResult { End = success ? MissionEnd.Success : MissionEnd.NoWeapon }, Damaged(random, success, difficulty));
                if (state.CanDowngrade)
                {
                    downgrades++;
                    state.RepairByDowngrade();
                }
                else
                {
                    if (state.EmergencyRepair) emergency++;
                    state.Repair();
                }
                if (!state.CanStart) stuck++;
                state.Refill();
                Shop(state, random, keepsReserve);
                for (; reached < state.Garage.Level; reached++) toLevel[reached + 1].Add(played + 1);
            }
            missionsPlayed.Add(played);
            money.Add(state.Money);
            if (missions.All(m => state.IsDone(m, Difficulty.Hard))) all++;
        }
        string Median(List<int> list) => list.Count == 0 ? "nikdy" : $"{list.OrderBy(x => x).ElementAt(list.Count / 2)} ({100 * list.Count / Players} %)";
        return $"{name}: stupeň 2 po {Median(toLevel[2])}, 3 po {Median(toLevel[3])}, 4 po {Median(toLevel[4])} misích; všech 9 úkolů {100 * all / Players} %, misí {Median(missionsPlayed)}; downgradů na hráče {(float)downgrades / Players:0.00}, nouzových oprav {(float)emergency / Players:0.00}, peníze na konci {Median(money)}, slepých uliček {stuck}";
    }

    static VehicleCondition Damaged(Random random, bool success, Difficulty difficulty)
    {
        var tank = VehicleCondition.Fresh(Stock);
        var hits = success ? random.Next(0, 3 + 2 * (int)difficulty) : random.Next(3, 9);
        for (var i = 0; i < hits; i++)
        {
            tank.Zones[random.Next(8)] *= .9f;
            if (random.Next(2) == 0) tank.Parts[random.Next(9)] = (PartStatus)random.Next(1, 3);
        }
        tank.Ammo[1] = random.Next(9);
        tank.Ammo[2] = random.Next(9);
        return tank;
    }

    static void Shop(CampaignState state, Random random, bool keepsReserve)
    {
        for (var i = 0; i < 12; i++)
        {
            var item = random.Next(10) switch
            {
                < 4 => new Item(ItemKind.Level), < 7 => new Item(ItemKind.Thickness, random.Next(2) == 0 ? 0 : 5), < 9 => new Item(ItemKind.Training, random.Next(3)), _ => new Item(ItemKind.Era)
            };
            if (keepsReserve && state.Money - state.Garage.Price(item) < state.SafeReserve) continue;
            state.Buy(item);
        }
    }

    public static string Run()
    {
        T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/Game/Data/" + path);
        var missions = new[] { "FindAndDestroy", "HoldTheBridge", "Pursuit" }.Select(n => Load<MissionDefinition>($"Missions/{n}.asset")).ToArray();
        var text = new StringBuilder();
        foreach (var (name, win, reserve) in new[]
                 {
                     ("Slabší hráč, utrácí všechno", new[] { .7f, .4f, .15f }, false), ("Slabší hráč s rezervou", new[] { .7f, .4f, .15f }, true),
                     ("Průměrný hráč s rezervou", new[] { .9f, .65f, .35f }, true), ("Dobrý hráč, utrácí všechno", new[] { .97f, .85f, .6f }, false)
                 })
            text.AppendLine(Kind(name, win, reserve, Load<EconomyRules>("EconomyRules.asset"), Load<GarageRules>("GarageRules.asset"), Load<CombatRules>("CombatRules.asset"), missions));
        System.IO.File.WriteAllText("Temp/campaign.txt", text.ToString());
        return "written to Temp/campaign.txt";
    }
}
