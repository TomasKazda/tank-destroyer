using System;
using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>What the debriefing shows.</summary>
    public sealed class MissionResult
    {
        public MissionDefinition Mission;
        public Difficulty Difficulty;
        public MissionEnd End;
        public int Reward, Knocked, Enemies, Hits, Shots;
        public float Seconds;
        public bool Success => End == MissionEnd.Success;
    }

    public enum BuyResult { Ok, NoMoney, RepairFirst, LevelTooLow, AlreadyOwned, TooHeavy }

    /// <summary>Money, the tank and finished missions between the scenes. Every payment happens at most once.</summary>
    public sealed class CampaignState
    {
        static readonly AmmoType[] Free = { AmmoType.ArmorPiercing, AmmoType.MachineGun };

        readonly EconomyRules _rules;
        readonly int[] _stock;
        readonly HashSet<string> _done = new(), _lessons = new();
        MissionDefinition _running;
        Difficulty _difficulty;

        /// <param name="stock">Full load by AmmoType.</param>
        public CampaignState(EconomyRules rules, int[] stock, GarageRules prices = null, CombatRules combat = null)
        {
            Garage = new Garage(prices ? prices : ScriptableObject.CreateInstance<GarageRules>(), combat ? combat : ScriptableObject.CreateInstance<CombatRules>());
            _rules = rules;
            _stock = stock;
            Tank = VehicleCondition.Fresh(stock);
        }

        /// <summary>"repair" or "refill" and how much, or "downgrade" and the level left. "lesson" and "lessons" bring money, their amount is negative.</summary>
        public event Action<string, int> Paid;

        /// <summary>What was bought or sold; the amount is negative for a sale.</summary>
        public event Action<Item, int> Traded;
        /// <summary>Something worth saving has happened.</summary>
        public event Action Changed;

        public Garage Garage { get; private set; }
        public int Money { get; private set; }
        public VehicleCondition Tank { get; private set; }
        public MissionResult LastResult { get; private set; }
        public bool CanStart => !Tank.NeedsRepair;

        static string Task(MissionDefinition mission, Difficulty difficulty) => $"{mission.TextKey}/{difficulty}";
        public bool IsDone(MissionDefinition mission, Difficulty difficulty) => _done.Contains(Task(mission, difficulty));
        /// <summary>Easy from the start, the rest after the one below.</summary>
        public bool IsUnlocked(MissionDefinition mission, Difficulty difficulty) => difficulty == Difficulty.Easy || IsDone(mission, difficulty - 1);
        public int RewardFor(MissionDefinition mission, Difficulty difficulty) => Mathf.RoundToInt(mission.At(difficulty).Reward * (IsDone(mission, difficulty) ? _rules.RepeatedReward : 1));

        public int RepairPrice => LastResult == null ? 0 : Economy.RepairCost(Tank, LastResult.Success ? LastResult.Reward : LastResult.Mission.At(LastResult.Difficulty).Reward, !LastResult.Success, _rules);
        bool TooPoor => Tank.NeedsRepair && Money < RepairPrice;
        /// <summary>The money is not enough and there is no level to give up, the workshop takes what there is.</summary>
        public bool EmergencyRepair => TooPoor && Garage.Level == 1;
        public int RefillPrice => Economy.RefillCost(Tank, _stock, _rules);

        public void Begin(MissionDefinition mission, Difficulty difficulty = Difficulty.Easy)
        {
            (_running, _difficulty) = (mission, difficulty);
            Changed?.Invoke();
        }

        public SaveData ToSave()
        {
            var save = new SaveData { Version = SaveData.Current, Money = Money, Garage = Garage.Data, Tank = Tank };
            save.Done = new string[_done.Count];
            _done.CopyTo(save.Done);
            save.Lessons = new string[_lessons.Count];
            _lessons.CopyTo(save.Lessons);
            if (_running) (save.Running, save.RunningDifficulty) = (_running.TextKey, _difficulty);
            if (LastResult is not { } last) return save;
            (save.LastMission, save.LastDifficulty, save.LastEnd, save.LastReward) = (last.Mission.TextKey, last.Difficulty, last.End, last.Reward);
            (save.LastKnocked, save.LastEnemies, save.LastHits, save.LastShots, save.LastSeconds) = (last.Knocked, last.Enemies, last.Hits, last.Shots, last.Seconds);
            return save;
        }

        /// <summary>A mission interrupted by closing the game counts as a withdrawal with the tank as it set out.</summary>
        /// <param name="find">Mission by its text key; null = this version does not know it.</param>
        public static CampaignState From(SaveData save, Func<string, MissionDefinition> find, EconomyRules rules, int[] stock, GarageRules prices = null, CombatRules combat = null)
        {
            var state = new CampaignState(rules, stock, prices, combat) { Money = save.Money, Tank = save.Tank };
            state.Garage = state.Garage.With(save.Garage);
            state._done.UnionWith(save.Done);
            state._lessons.UnionWith(save.Lessons ?? Array.Empty<string>());
            if (find(save.LastMission) is { } last && last) state.LastResult = new MissionResult
            {
                Mission = last, Difficulty = save.LastDifficulty, End = save.LastEnd, Reward = save.LastReward,
                Knocked = save.LastKnocked, Enemies = save.LastEnemies, Hits = save.LastHits, Shots = save.LastShots, Seconds = save.LastSeconds
            };
            if (find(save.Running) is not { } running || !running) return state;
            state.Begin(running, save.RunningDifficulty);
            state.Finish(new MissionResult { End = MissionEnd.Withdrawn }, save.Tank);
            return state;
        }

        public bool IsLessonDone(string lesson) => _lessons.Contains(lesson);

        /// <summary>The tank and the last mission stay as they are, a lesson takes place with a borrowed copy.</summary>
        /// <returns>What was paid; 0 = it had been paid before.</returns>
        public int FinishLesson(string lesson, int reward) => Reward("lesson", new[] { (lesson, reward) });

        /// <summary>All lessons that have not been paid yet, at once.</summary>
        public int SkipLessons(IEnumerable<(string lesson, int reward)> all) => Reward("lessons", all);

        int Reward(string what, IEnumerable<(string lesson, int reward)> lessons)
        {
            var total = 0;
            foreach (var (lesson, reward) in lessons)
                if (_lessons.Add(lesson)) total += reward;
            if (total == 0) return 0;
            Money += total;
            Paid?.Invoke(what, -total);
            Changed?.Invoke();
            return total;
        }

        /// <summary>The reward comes before the repair. A mission that is not running changes nothing.</summary>
        public void Finish(MissionResult result, VehicleCondition tank)
        {
            if (!_running) return;
            result.Mission = _running;
            result.Difficulty = _difficulty;
            result.Reward = result.Success ? RewardFor(_running, _difficulty) : 0;
            Money += result.Reward;
            if (result.Success) _done.Add(Task(_running, _difficulty));
            LastResult = result;
            Tank = tank;
            foreach (var type in Free) Tank.Ammo[(int)type] = _stock[(int)type];
            _running = null;
            Changed?.Invoke();
        }

        public void Repair()
        {
            if (!Tank.NeedsRepair || CanDowngrade) return;
            var price = Math.Min(Money, RepairPrice);
            Spend(price);
            var ammo = Tank.Ammo;
            Tank = VehicleCondition.Fresh(ammo);
            Paid?.Invoke("repair", price);
            Changed?.Invoke();
        }

        /// <summary>The money is not enough and there is a level to give up.</summary>
        public bool CanDowngrade => TooPoor && Garage.Level > 1;

        /// <summary>The workshop mends everything and keeps one vehicle level; the money stays.</summary>
        public void RepairByDowngrade()
        {
            if (!CanDowngrade) return;
            Garage.Downgrade();
            Tank = VehicleCondition.Fresh(Tank.Ammo);
            Paid?.Invoke("downgrade", Garage.Level);
            Changed?.Invoke();
        }

        /// <summary>What a purchase would end with.</summary>
        public BuyResult CanBuy(Item item)
        {
            if (Garage.Owns(item)) return BuyResult.AlreadyOwned;
            if (Garage.Level < Garage.NeededLevel(item)) return BuyResult.LevelTooLow;
            if (Tank.NeedsRepair) return BuyResult.RepairFirst;
            if (Money < Garage.Price(item)) return BuyResult.NoMoney;
            return item.Kind is ItemKind.Level or ItemKind.Training || Garage.Fits(Garage.With(item)) ? BuyResult.Ok : BuyResult.TooHeavy;
        }

        /// <summary>The bought thing is put on at once.</summary>
        public BuyResult Buy(Item item)
        {
            var result = CanBuy(item);
            if (result != BuyResult.Ok) return result;
            var price = Garage.Price(item);
            Spend(price);
            Garage.Add(item);
            Traded?.Invoke(item, price);
            Changed?.Invoke();
            return result;
        }

        /// <returns>False when it is on the tank or not owned at all.</returns>
        public bool Sell(Item item)
        {
            if (!Garage.Remove(item)) return false;
            var price = Garage.SellPrice(item);
            Money += price;
            Traded?.Invoke(item, -price);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Another build from owned things, free of charge.</summary>
        public UseResult Use(VehicleBuild build)
        {
            var result = Garage.TryUse(build);
            if (result == UseResult.Ok) Changed?.Invoke();
            return result;
        }

        /// <summary>The hardest difficulty open anywhere.</summary>
        public Difficulty HighestUnlocked
        {
            get
            {
                var highest = Difficulty.Easy;
                for (var d = Difficulty.Easy; d < Difficulty.Hard; d++)
                    foreach (var task in _done)
                        if (task.EndsWith("/" + d)) highest = d + 1;
                return highest;
            }
        }

        /// <summary>Covers two of the dearest repairs after a failure.</summary>
        public int SafeReserve => Mathf.RoundToInt(2 * _rules.Reward[(int)HighestUnlocked] * _rules.MostOfReward * _rules.AfterFailure);

        /// <returns>False when nothing was bought: repairs come first, or there is not enough money.</returns>
        public bool Refill()
        {
            var price = RefillPrice;
            if (Tank.NeedsRepair || price == 0 || Money < price) return false;
            Spend(price);
            Tank = VehicleCondition.Fresh(_stock);
            Paid?.Invoke("refill", price);
            Changed?.Invoke();
            return true;
        }

        public void Spend(int amount) => Money = Math.Max(0, Money - amount);
    }
}
