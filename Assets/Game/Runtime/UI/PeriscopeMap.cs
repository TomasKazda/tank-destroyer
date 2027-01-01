using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Small map in the corner of the periscope: where we are, where we look, who is where and whom the gunner has.</summary>
    public sealed class PeriscopeMap : MonoBehaviour
    {
        const float Side = 330, MetersShown = 900;

        CrewStation _station;
        CameraRig _rig;
        GameObject _root;
        Camera _camera;
        RawImage _image;
        MapPainter _painter;
        MapProjection _projection = new() { MetersPerView = MetersShown };

        public bool IsOpen => _root.activeSelf;
        public IReadOnlyList<int> ShownEnemies => _painter.Shown;

        public void Init(CrewStation station)
        {
            _station = station;
            _rig = station.GetComponent<CameraRig>();
            var frame = Ui.Pane("PeriscopeMap", transform, Vector2.one, new Vector2(-24, -64), Vector2.one * (Side + 6));
            _root = frame.gameObject;
            var area = Ui.Rect("Area", frame, Vector2.zero, Vector2.one * 3, Vector2.one * Side);
            area.gameObject.AddComponent<RectMask2D>();
            _image = Ui.Rect("Picture", area, Vector2.zero, Vector2.zero, Vector2.one * Side).gameObject.AddComponent<RawImage>();
            _image.raycastTarget = false;
            var overlay = Ui.Rect("Markers", area, Vector2.zero, Vector2.zero, Vector2.one * Side).gameObject.AddComponent<MapOverlay>();
            overlay.raycastTarget = false;
            _painter = new MapPainter(station, overlay) { KeepInside = true };
            _camera = MapView.NewCamera(_root.transform);
            _root.SetActive(false);
        }

        void OnDestroy() => Release();

        void Release()
        {
            if (!_camera || !_camera.targetTexture) return;
            var texture = _camera.targetTexture;
            _camera.targetTexture = null;
            Destroy(texture);
        }

        void LateUpdate()
        {
            _root.SetActive(_station.OnPeriscope);
            if (!IsOpen) return;
            var tank = _station.transform.position;
            _projection.Center = new Vector2(tank.x, tank.z);
            if (!MapView.Picture(_camera, _image, _projection, 1)) Live(tank);
            _painter.Draw(_projection, Vector2.one * Side, .75f);
            _painter.DrawView(_rig.SightDirection, Camera.VerticalToHorizontalFieldOfView(_rig.FieldOfView, (float)Screen.width / Screen.height), Side);
        }

        void Live(Vector3 tank)
        {
            var pixels = Mathf.Max(64, Mathf.RoundToInt(Side * Screen.height / 1080f));
            if (!_camera.targetTexture || _camera.targetTexture.width != pixels)
            {
                Release();
                _image.texture = _camera.targetTexture = new RenderTexture(pixels, pixels, 24) { name = "PeriscopeMap" };
            }
            MapView.Place(_camera, _projection, tank.y);
        }
    }
}
