using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankDestroyer.Game
{
    /// <summary>Lays the links of one track around the wheels and moves them as the tank drives.</summary>
    [DefaultExecutionOrder(50)] // after the chassis has placed the wheels
    public sealed class TankTrack : MonoBehaviour
    {
        public bool Left;
        public Mesh Link;
        public Material Material;
        public Transform Front, Rear;
        public float WheelRadius = .35f, EndRadius = .25f;
        public int Links = 101;
        [Tooltip("The links are drawn only while this part is on screen; a plain belt replaces them in the distance")] public Renderer Near;

        readonly TrackPath _path = new();
        Vector3[] _circles;
        Matrix4x4[] _matrices;
        TankChassis _chassis;
        Transform[] _wheels;
        float _travelled, _frontTurn, _rearTurn;

        void Awake()
        {
            _chassis = GetComponentInParent<TankChassis>();
            var sockets = GetComponentInParent<TankSockets>();
            _wheels = Left ? sockets.WheelsLeft : sockets.WheelsRight;
            _matrices = new Matrix4x4[Links];
            _circles = new Vector3[_wheels.Length + 2];
        }

        void LateUpdate()
        {
            if (!Near.isVisible) return;
            var step = _chassis.TrackSpeed(Left) * Time.deltaTime;
            Turn(Front, ref _frontTurn, step);
            Turn(Rear, ref _rearTurn, step);

            _circles[0] = Circle(Front, EndRadius);
            _circles[1] = Circle(Rear, EndRadius);
            for (var i = 0; i < _wheels.Length; i++) _circles[i + 2] = Circle(_wheels[i], WheelRadius);
            _path.Build(_circles);

            _travelled = Mathf.Repeat(_travelled - step, _path.Length); // the upper run moves forward
            var spacing = _path.Length / Links;
            var side = transform.InverseTransformPoint(Front.position).x;
            var toWorld = transform.localToWorldMatrix;
            for (var i = 0; i < Links; i++)
            {
                var middle = _travelled + i * spacing;
                var a = _path.At(middle - spacing / 2).point;
                var b = _path.At(middle + spacing / 2).point;
                var along = (b - a).normalized;
                var outward = new Vector3(0, -along.x, along.y); // counter-clockwise belt: outside is on its right hand
                var center = (a + b) / 2;
                _matrices[i] = toWorld * Matrix4x4.TRS(new Vector3(side, center.y, center.x),
                    Quaternion.LookRotation(new Vector3(0, -along.y, -along.x), outward), Vector3.one);
            }

            var view = new RenderParams(Material)
            {
                shadowCastingMode = Near.shadowCastingMode, receiveShadows = true, layer = gameObject.layer,
                worldBounds = new Bounds(transform.position, Vector3.one * 9)
            };
            Graphics.RenderMeshInstanced(view, Link, 0, _matrices);
        }

        Vector3 Circle(Transform wheel, float radius)
        {
            var p = transform.InverseTransformPoint(wheel.position);
            return new Vector3(p.z, p.y, radius);
        }

        void Turn(Transform wheel, ref float angle, float step)
        {
            angle = Mathf.Repeat(angle + step / EndRadius * Mathf.Rad2Deg, 360);
            wheel.localRotation = Quaternion.Euler(angle, 0, 0);
        }
    }
}
