using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Full screen map for the navigator: route planning and marking of spotted enemies.</summary>
    [RequireComponent(typeof(CrewStation), typeof(AutoNavigator), typeof(AutoDriver))]
    public sealed class MapView : MonoBehaviour
    {
        const float MinMeters = 150, MaxMeters = 1200, ZoomStep = 1.25f, PanViewsPerSecond = .7f;
        const float ClickRadius = 14, CameraHeight = 140;

        static readonly Color Own = new(.55f, .85f, 1f), RouteColor = new(.55f, .85f, 1f, .8f),
            Enemy = new(.95f, .3f, .2f), Marked = new(1f, .85f, .2f), Wreck = new(.12f, .12f, .12f), SafeColor = new(.6f, 1f, .6f, .9f);

        readonly List<int> _shown = new(), _remembered = new();
        CrewStation _station;
        TankInput _input;
        AutoNavigator _navigator;
        AutoDriver _driver;
        GameObject _root;
        Camera _camera;
        RawImage _image;
        MapOverlay _overlay;
        MissionDirector _director;
        MapProjection _projection = new() { MetersPerView = 300 };

        /// <summary>The navigator's safe way is drawn.</summary>
        public bool ShowsOffer { get; private set; }
        public bool IsOpen => _root.activeSelf;
        public float MetersPerView => _projection.MetersPerView;
        public IReadOnlyList<int> ShownEnemies => _shown;
        /// <summary>Drawn faintly where they were last seen.</summary>
        public IReadOnlyList<int> RememberedEnemies => _remembered;
        public int CameraMask => _camera.cullingMask;

        static Vector2 ScreenSize => new(Screen.width, Screen.height);
        static float Aspect => (float)Screen.width / Screen.height;
        static float PixelScale => Mathf.Max(1, Screen.height / 1080f);

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _navigator = GetComponent<AutoNavigator>();
            _driver = GetComponent<AutoDriver>();

            _root = new GameObject("Map");
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _image = FullScreen<RawImage>("Picture");
            _overlay = FullScreen<MapOverlay>("Markers");

            _camera = new GameObject("MapCamera").AddComponent<Camera>();
            _camera.transform.SetParent(_root.transform, false);
            _camera.orthographic = true;
            _camera.cullingMask = ~LayerMask.GetMask("Enemy"); // only spotted enemies may appear, as markers
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(.12f, .13f, .12f);
            _camera.farClipPlane = CameraHeight + 100;
            _camera.GetUniversalAdditionalCameraData().renderShadows = false;
            _root.SetActive(false);
        }

        T FullScreen<T>(string name) where T : Graphic
        {
            var graphic = new GameObject(name).AddComponent<T>();
            var rect = graphic.rectTransform;
            rect.SetParent(_root.transform, false);
            rect.anchorMin = rect.pivot = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            graphic.raycastTarget = false;
            return graphic;
        }

        void OnEnable()
        {
            _station.RoleChanged += OnRoleChanged;
            _input.MapSelectPressed += OnSelect;
            _input.MapRemoveLastPressed += _station.Orders.RemoveLastWaypoint;
            _input.MapClearPressed += _station.Orders.ClearRoute;
        }

        void OnDisable()
        {
            _station.RoleChanged -= OnRoleChanged;
            _input.MapSelectPressed -= OnSelect;
            _input.MapRemoveLastPressed -= _station.Orders.RemoveLastWaypoint;
            _input.MapClearPressed -= _station.Orders.ClearRoute;
        }

        void OnDestroy()
        {
            ReleaseTexture();
            if (_root) Destroy(_root);
        }

        void OnRoleChanged(CrewRole from, CrewRole to)
        {
            if (IsOpen == _station.OnMap) return;
            _root.SetActive(_station.OnMap);
            if (!IsOpen) return;
            _projection.Center = new Vector2(transform.position.x, transform.position.z);
            Refresh();
        }

        public Vector2 WorldToScreen(Vector3 world) => _projection.WorldToView(world, Aspect) * ScreenSize;

        void OnSelect(Vector2 pixel)
        {
            if (!IsOpen) return;
            if (EnemyAt(pixel) is { } id)
            {
                _station.Marks.Toggle(id);
                return;
            }
            if (!_driver.TryAddWaypoint(_projection.ViewToWorld(pixel / ScreenSize, Aspect))) _station.Announce("map.unreachable");
        }

        int? EnemyAt(Vector2 pixel)
        {
            int? best = null;
            var nearest = ClickRadius * PixelScale;
            foreach (var target in BattleRegistry.Active.Targets)
            {
                var id = target.Id;
                var seen = _shown.Contains(id);
                if (!seen && !_remembered.Contains(id)) continue;
                var distance = Vector2.Distance(pixel, WorldToScreen(seen ? target.AimPoint : _navigator.LastSeen(id).Value));
                if (distance > nearest) continue;
                nearest = distance;
                best = id;
            }
            return best;
        }

        void LateUpdate()
        {
            if (!IsOpen) return;
            _projection.Center += _input.MapPan * (_projection.MetersPerView * PanViewsPerSecond * Time.deltaTime);
            if (_input.Zoom != 0)
                _projection.MetersPerView = Mathf.Clamp(_projection.MetersPerView * Mathf.Pow(ZoomStep, -_input.Zoom), MinMeters, MaxMeters);
            Refresh();
        }

        void Refresh()
        {
            MatchTextureToScreen();
            _camera.orthographicSize = _projection.MetersPerView / 2;
            _camera.transform.SetPositionAndRotation(
                new Vector3(_projection.Center.x, transform.position.y + CameraHeight, _projection.Center.y), Quaternion.Euler(90, 0, 0));

            _overlay.Clear();
            var tank = WorldToScreen(transform.position);
            var previous = tank;
            foreach (var point in _station.Orders.Route)
            {
                var next = WorldToScreen(point);
                _overlay.Line(previous, next, 3 * PixelScale, RouteColor);
                _overlay.Diamond(next, 7 * PixelScale, RouteColor);
                previous = next;
            }

            DrawOffer(tank);
            DrawSearchArea();
            foreach (var wreck in BattleRegistry.Active.Wrecks)
                if (wreck) _overlay.Diamond(WorldToScreen(wreck.position), 7 * PixelScale, Wreck);

            _remembered.Clear();
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (!_navigator.Remembers(target.Id) || _navigator.LastSeen(target.Id) is not { } place) continue;
                _remembered.Add(target.Id);
                if (_station.Marks.IsMarked(target.Id)) _overlay.Diamond(WorldToScreen(place), 13 * PixelScale, new Color(Marked.r, Marked.g, Marked.b, .45f));
                _overlay.Diamond(WorldToScreen(place), 9 * PixelScale, new Color(Enemy.r, Enemy.g, Enemy.b, .45f));
            }

            _shown.Clear();
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (!_navigator.IsSpotted(target.Id)) continue;
                _shown.Add(target.Id);
                var at = WorldToScreen(target.AimPoint);
                if (_navigator.PreciseAim.Has(target.Id)) _overlay.Diamond(at, 20 * PixelScale, Color.white);
                if (_station.Marks.IsMarked(target.Id)) _overlay.Diamond(at, 15 * PixelScale, Marked);
                _overlay.Diamond(at, 10 * PixelScale, Enemy);
            }
            _overlay.Arrow(tank, new Vector2(transform.forward.x, transform.forward.z), 14 * PixelScale, Own);
        }

        void DrawSearchArea()
        {
            const int sides = 48;
            if (!_director) _director = FindAnyObjectByType<MissionDirector>();
            if (!_director || _director.SearchArea is not { } area || !_director.Site || !_director.Site.Alive || _navigator.IsSpotted(_director.Site.Id)) return;
            var previous = WorldToScreen(area.centre + Vector3.forward * area.radius);
            for (var i = 1; i <= sides; i++)
            {
                var next = WorldToScreen(area.centre + Quaternion.Euler(0, 360f * i / sides, 0) * Vector3.forward * area.radius);
                if (i % 2 == 0) _overlay.Line(previous, next, 3 * PixelScale, Enemy);
                previous = next;
            }
        }

        void DrawOffer(Vector2 tank)
        {
            const float dash = 14, gap = 10;
            ShowsOffer = TryGetComponent<RouteOffer>(out var offer) && offer.Points.Count > 0;
            if (!ShowsOffer) return;
            var from = tank;
            foreach (var point in offer.Points)
            {
                var to = WorldToScreen(point);
                var way = (to - from).normalized;
                var length = Vector2.Distance(from, to);
                for (var at = 0f; at < length; at += (dash + gap) * PixelScale)
                    _overlay.Line(from + way * at, from + way * Mathf.Min(length, at + dash * PixelScale), 3 * PixelScale, SafeColor);
                from = to;
            }
            _overlay.Diamond(from, 7 * PixelScale, SafeColor);
        }

        void MatchTextureToScreen()
        {
            var texture = _camera.targetTexture;
            if (texture && texture.width == Screen.width && texture.height == Screen.height) return;
            ReleaseTexture();
            _camera.targetTexture = new RenderTexture(Screen.width, Screen.height, 24) { name = "Map" };
            _image.texture = _camera.targetTexture;
        }

        void ReleaseTexture()
        {
            if (!_camera || !_camera.targetTexture) return;
            var texture = _camera.targetTexture;
            _camera.targetTexture = null;
            Destroy(texture);
        }
    }
}
