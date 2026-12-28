using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>A pole or a thin tree that falls when a vehicle drives into it. It stops nothing and hides nobody.</summary>
    public sealed class Knockable : MonoBehaviour
    {
        const float DegPerSecSquared = 70, Lying = 84;

        [Tooltip("Go away together with it, for example wires")] public GameObject[] Attached = System.Array.Empty<GameObject>();
        Quaternion _upright;
        Vector3 _axis;
        float _angle, _speed;

        public bool Fallen { get; private set; }

        void Awake()
        {
            _upright = transform.rotation;
            enabled = false;
        }

        void OnTriggerEnter(Collider other)
        {
            if (Fallen || !other.attachedRigidbody || other.attachedRigidbody.isKinematic) return;
            Fallen = enabled = true;
            var way = Vector3.ProjectOnPlane(other.attachedRigidbody.linearVelocity, Vector3.up);
            if (way.sqrMagnitude < .01f) way = Vector3.ProjectOnPlane(transform.position - other.attachedRigidbody.position, Vector3.up);
            _axis = Vector3.Cross(Vector3.up, way.normalized);
            _speed = 25;
            BattleEvents.Topple(transform.position);
            foreach (var thing in Attached)
                if (thing) thing.SetActive(false);
        }

        void Update()
        {
            _speed += DegPerSecSquared * Time.deltaTime;
            _angle = Mathf.Min(Lying, _angle + _speed * Time.deltaTime);
            transform.rotation = Quaternion.AngleAxis(_angle, _axis) * _upright;
            if (_angle >= Lying) enabled = false;
        }
    }
}
