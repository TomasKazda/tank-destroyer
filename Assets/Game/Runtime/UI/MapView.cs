using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Map for the navigator in the middle of the desk: route planning and marking of spotted enemies.</summary>
    [RequireComponent(typeof(CrewStation), typeof(AutoNavigator), typeof(AutoDriver))]
    public sealed class MapView : MonoBehaviour
    {
        const float MinMeters = 150, MaxMeters = 1200, ZoomStep = 1.25f, PanViewsPerSecond = .7f;
        const float ClickRadius = 14, CameraHeight = 140;

        CrewStation _station;
        TankInput _input;
        AutoNavigator _navigator;
        AutoDriver _driver;
        GameObject _root;
        Camera _camera;
        RawImage _image;
        RectTransform _frame;
        MapPainter _painter;
        Hud _hud;
        Camera _hidden;
        int _seen;
        MapProjection _projection = new() { MetersPerView = 300 };

        /// <summary>The navigator's safe way is drawn.</summary>
        public bool ShowsOffer => _painter.ShowsOffer;
        public bool IsOpen => _root.activeSelf;
        public float MetersPerView => _projection.MetersPerView;
        public IReadOnlyList<int> ShownEnemies => _painter.Shown;
        /// <summary>Drawn faintly where they were last seen.</summary>
        public IReadOnlyList<int> RememberedEnemies => _painter.Remembered;
        public int CameraMask => _camera.cullingMask;

        /// <summary>The free rectangle of the desk, in pixels. Picture, signs and clicks all live in it.</summary>
        Rect Area => _hud.Table.AreaPixels;
        float Aspect => Area.width / Area.height;
        static float PixelScale => Mathf.Max(1, Screen.height / 1080f);

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _navigator = GetComponent<AutoNavigator>();
            _driver = GetComponent<AutoDriver>();
            _hud = GetComponent<Hud>();

            _root = new GameObject("Map");
            var canvas = _root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _frame = new GameObject("Area").AddComponent<RectTransform>();
            _frame.SetParent(_root.transform, false);
            _frame.anchorMin = _frame.anchorMax = _frame.pivot = Vector2.zero;
            _frame.gameObject.AddComponent<RectMask2D>(); // signs outside the map would lie on the desk
            _image = Fitted<RawImage>("Picture");
            _painter = new MapPainter(_station, Fitted<MapOverlay>("Markers"));

            _camera = NewCamera(_root.transform);
            _root.SetActive(false);
        }

        /// <summary>Looks straight down and never draws enemies.</summary>
        internal static Camera NewCamera(Transform parent)
        {
            var camera = new GameObject("MapCamera").AddComponent<Camera>();
            camera.transform.SetParent(parent, false);
            camera.orthographic = true;
            camera.cullingMask = ~LayerMask.GetMask("Enemy"); // only spotted enemies may appear, as markers
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .13f, .12f);
            camera.farClipPlane = CameraHeight + 100;
            camera.GetUniversalAdditionalCameraData().renderShadows = false;
            return camera;
        }

        /// <summary>The drawn picture of the land instead of a live camera, if this map has one.</summary>
        internal static bool Picture(Camera camera, RawImage image, in MapProjection projection, float aspect)
        {
            var picture = MapPicture.Active;
            camera.enabled = !picture;
            if (picture) picture.Show(image, projection, aspect);
            else image.uvRect = new Rect(0, 0, 1, 1);
            return picture;
        }

        internal static void Place(Camera camera, in MapProjection projection, float height)
        {
            camera.orthographicSize = projection.MetersPerView / 2;
            camera.transform.SetPositionAndRotation(new Vector3(projection.Center.x, height + CameraHeight, projection.Center.y), Quaternion.Euler(90, 0, 0));
        }

        T Fitted<T>(string name) where T : Graphic
        {
            var graphic = new GameObject(name).AddComponent<T>();
            var rect = graphic.rectTransform;
            rect.SetParent(_frame, false);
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
            HideWorld(false);
            if (_root) Destroy(_root);
        }

        void OnRoleChanged(CrewRole from, CrewRole to)
        {
            if (IsOpen == _station.OnMap) return;
            _root.SetActive(_station.OnMap);
            HideWorld(IsOpen && MapPicture.Active);
            if (!IsOpen) return;
            _projection.Center = new Vector2(transform.position.x, transform.position.z);
            Refresh();
        }

        /// <summary>The map and the desk cover the whole screen, so nothing has to be drawn behind it.</summary>
        void HideWorld(bool hide)
        {
            if (hide && !_hidden && Camera.main is { } camera && camera)
            {
                (_hidden, _seen) = (camera, camera.cullingMask);
                camera.cullingMask = 0;
            }
            else if (!hide && _hidden)
            {
                _hidden.cullingMask = _seen;
                _hidden = null;
            }
        }

        public Vector2 WorldToScreen(Vector3 world) => Area.min + _projection.WorldToView(world, Aspect) * Area.size;

        void OnSelect(Vector2 pixel)
        {
            if (!IsOpen || _hud.TakesClick(pixel) || !Area.Contains(pixel)) return;
            if (EnemyAt(pixel) is { } id)
            {
                _station.Marks.Toggle(id);
                return;
            }
            if (!_driver.TryAddWaypoint(_projection.ViewToWorld((pixel - Area.min) / Area.size, Aspect))) _station.Announce("map.unreachable");
        }

        int? EnemyAt(Vector2 pixel)
        {
            int? best = null;
            var nearest = ClickRadius * PixelScale;
            foreach (var target in BattleRegistry.Active.Targets)
            {
                var id = target.Id;
                var seen = _painter.Shown.Contains(id);
                if (!seen && !_painter.Remembered.Contains(id)) continue;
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
            var area = Area;
            (_frame.anchoredPosition, _frame.sizeDelta) = (area.min, area.size);
            if (!Picture(_camera, _image, _projection, Aspect))
            {
                MatchTexture(Mathf.Max(1, Mathf.RoundToInt(area.width)), Mathf.Max(1, Mathf.RoundToInt(area.height)));
                Place(_camera, _projection, transform.position.y);
            }
            _painter.Draw(_projection, area.size, PixelScale);
        }

        void MatchTexture(int width, int height)
        {
            var texture = _camera.targetTexture;
            if (texture && _image.texture == texture && texture.width == width && texture.height == height) return;
            ReleaseTexture();
            _camera.targetTexture = new RenderTexture(width, height, 24) { name = "Map" };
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
