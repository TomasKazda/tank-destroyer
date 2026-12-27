using System;

namespace TankDestroyer.Core
{
    public enum VehiclePart { Engine, LeftTrack, RightTrack, TurretDrive, Cannon, MachineGun, Optics, Aps, AmmoRack }
    public enum PartStatus { Ok, Damaged, Disabled }

    /// <summary>State of each part and what it means for driving and shooting. Part 6 of the design.</summary>
    public sealed class PartsState
    {
        readonly PartStatus[] _status = new PartStatus[Enum.GetValues(typeof(VehiclePart)).Length];
        readonly CombatRules _rules;

        /// <param name="status">Damage from earlier, by part; null = everything works.</param>
        public PartsState(CombatRules rules, PartStatus[] status = null)
        {
            _rules = rules;
            status?.CopyTo(_status, 0);
        }

        public PartStatus this[VehiclePart part] => _status[(int)part];
        public event Action<VehiclePart> Changed;

        public void Damage(VehiclePart part, int steps) => Set(part, (PartStatus)Math.Min((int)this[part] + steps, (int)PartStatus.Disabled));

        /// <summary>In the field a part never gets better than damaged.</summary>
        public void RepairToDamaged(VehiclePart part)
        {
            if (this[part] == PartStatus.Disabled) Set(part, PartStatus.Damaged);
        }

        void Set(VehiclePart part, PartStatus status)
        {
            if (this[part] == status) return;
            _status[(int)part] = status;
            Changed?.Invoke(part);
        }

        public bool Works(VehiclePart part) => this[part] != PartStatus.Disabled;
        public bool CanDrive => Works(VehiclePart.Engine) && Works(VehiclePart.LeftTrack) && Works(VehiclePart.RightTrack);
        public bool CannonWorks => Works(VehiclePart.Cannon);

        public float EngineFactor => Factor(VehiclePart.Engine, _rules.DamagedEnginePower);
        public float SpeedFactor => Math.Min(Factor(VehiclePart.LeftTrack, _rules.DamagedTrackSpeed), Factor(VehiclePart.RightTrack, _rules.DamagedTrackSpeed));
        public float TurretFactor => Works(VehiclePart.TurretDrive) ? Factor(VehiclePart.TurretDrive, _rules.DamagedTurretSpeed) : _rules.HandCrankSpeed;
        public float SpreadFactor => this[VehiclePart.Cannon] == PartStatus.Ok ? 1 : _rules.DamagedCannonSpread;
        public float ReloadFactor => this[VehiclePart.Cannon] == PartStatus.Ok ? 1 : _rules.DamagedCannonReload;

        float Factor(VehiclePart part, float damaged) => this[part] switch
        {
            PartStatus.Ok => 1, PartStatus.Damaged => damaged, _ => 0
        };
    }
}
