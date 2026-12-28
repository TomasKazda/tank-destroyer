using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Shows the reactive blocks, slats and launchers the vehicle really has. A used block disappears.</summary>
    [RequireComponent(typeof(VehicleHealth), typeof(TankSockets))]
    public sealed class AddOnVisuals : MonoBehaviour
    {
        readonly List<(Renderer part, ArmorZone zone, int block)> _era = new();
        readonly List<(Renderer part, ArmorZone zone)> _slats = new();
        readonly List<Renderer> _aps = new();
        Renderer[] _eraFar;
        VehicleHealth _health;

        void Awake()
        {
            _health = GetComponent<VehicleHealth>();
            var far = new List<Renderer>();
            foreach (var part in GetComponentsInChildren<Renderer>(true))
            {
                if (part.name.StartsWith("Slat_")) _slats.Add((part, part.name switch
                {
                    "Slat_HullLeft" => ArmorZone.HullLeft, "Slat_HullRight" => ArmorZone.HullRight, "Slat_HullRear" => ArmorZone.HullRear, _ => ArmorZone.TurretRear
                }));
                else if (part.name.StartsWith("APS_")) _aps.Add(part);
                else if (part.name.StartsWith("ERA_LOD")) far.Add(part);
                else if (part.name.StartsWith("ERA_"))
                {
                    var at = transform.InverseTransformPoint(part.bounds.center);
                    var zone = at.x < -1.6f ? ArmorZone.HullLeft : at.x > 1.6f ? ArmorZone.HullRight : ArmorZone.HullFront;
                    _era.Add((part, zone, PartLayout.BlockOf(false, zone, at)));
                }
            }
            _eraFar = far.ToArray();
            _health.Equipped += Refresh;
            _health.WasHit += _ => Refresh();
            Refresh();
        }

        void Refresh()
        {
            if (_health.Armor == null) return; // its own Awake comes later and calls again
            var anyEra = false;
            foreach (var (part, zone, block) in _era) anyEra |= part.enabled = _health.Armor.HasEra(zone, block);
            foreach (var part in _eraFar) part.enabled = anyEra;
            foreach (var (part, zone) in _slats) part.enabled = _health.Armor.SlatHits(zone) > 0;
            foreach (var part in _aps) part.enabled = _health.Build.Aps;
        }
    }
}
