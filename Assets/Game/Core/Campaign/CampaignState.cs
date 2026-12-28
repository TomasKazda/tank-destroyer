using System;
using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>What the debriefing shows.</summary>
    public sealed class MissionResult
    {
        public MissionDefinition Mission;
        public MissionEnd End;
        public int Reward, Knocked, Enemies, Hits, Shots;
        public float Seconds;
        public bool Success => End == MissionEnd.Success;
    }

    /// <summary>Money, the tank and finished missions between the scenes. Every payment happens at most once.</summary>
    public sealed class CampaignState
    {
        static readonly AmmoType[] Free = { AmmoType.ArmorPiercing, AmmoType.MachineGun };

        readonly EconomyRules _rules;
        readonly int[] _stock;
        readonly HashSet<string> _done = new();
        MissionDefinition _running;

        /// <param name="stock">Full load by AmmoType.</param>
        public CampaignState(EconomyRules rules, int[] stock)
        {
            _rules = rules;
            _stock = stock;
            Tank = VehicleCondition.Fresh(stock);
        }

        /// <summary>"repair" or "refill" and how much.</summary>
        public event Action<string, int> Paid;

        public int Money { get; private set; }
        public VehicleCondition Tank { get; private set; }
        public MissionResult LastResult { get; private set; }
        public bool CanStart => !Tank.NeedsRepair;

        public bool IsDone(MissionDefinition mission) => _done.Contains(mission.TextKey);
        public int RewardFor(MissionDefinition mission) => Mathf.RoundToInt(mission.Reward * (IsDone(mission) ? _rules.RepeatedReward : 1));

        public int RepairPrice => LastResult == null ? 0 : Economy.RepairCost(Tank, LastResult.Success ? LastResult.Reward : LastResult.Mission.Reward, !LastResult.Success, _rules);
        /// <summary>The money is not enough, the workshop takes what there is.</summary>
        public bool EmergencyRepair => Money < RepairPrice;
        public int RefillPrice => Economy.RefillCost(Tank, _stock, _rules);

        public void Begin(MissionDefinition mission) => _running = mission;

        /// <summary>The reward comes before the repair. A mission that is not running changes nothing.</summary>
        public void Finish(MissionResult result, VehicleCondition tank)
        {
            if (!_running) return;
            result.Mission = _running;
            result.Reward = result.Success ? RewardFor(_running) : 0;
            Money += result.Reward;
            if (result.Success) _done.Add(_running.TextKey);
            LastResult = result;
            Tank = tank;
            foreach (var type in Free) Tank.Ammo[(int)type] = _stock[(int)type];
            _running = null;
        }

        public void Repair()
        {
            if (!Tank.NeedsRepair) return;
            var price = Math.Min(Money, RepairPrice);
            Spend(price);
            var ammo = Tank.Ammo;
            Tank = VehicleCondition.Fresh(ammo);
            Paid?.Invoke("repair", price);
        }

        /// <returns>False when nothing was bought: repairs come first, or there is not enough money.</returns>
        public bool Refill()
        {
            var price = RefillPrice;
            if (Tank.NeedsRepair || price == 0 || Money < price) return false;
            Spend(price);
            Tank = VehicleCondition.Fresh(_stock);
            Paid?.Invoke("refill", price);
            return true;
        }

        public void Spend(int amount) => Money = Math.Max(0, Money - amount);
    }
}
