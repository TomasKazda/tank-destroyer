using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Everything drawn over the picture of the land, the same on the big map and on the small one in the periscope.</summary>
    sealed class MapPainter
    {
        static readonly Color Own = new(.55f, .85f, 1f), RouteColor = new(.55f, .85f, 1f, .8f), Enemy = new(.95f, .3f, .2f), Marked = new(1f, .85f, .2f),
            Wreck = new(.12f, .12f, .12f), SafeColor = new(.6f, 1f, .6f, .9f), CoverColor = new(.95f, .92f, .75f, .9f);
        const float MovingMetresPerSecond = 1, HeadingSeconds = 6, EdgeMargin = 12;

        readonly CrewStation _station;
        readonly AutoNavigator _navigator;
        readonly AutoGunner _gunner;
        readonly MapOverlay _overlay;
        MissionDirector _director;
        LessonDirector _lesson;
        MapProjection _projection;
        Vector2 _size;
        float _scale;

        public readonly List<int> Shown = new(), Remembered = new();
        public bool ShowsOffer { get; private set; }
        /// <summary>Targets outside the picture wait at its edge.</summary>
        public bool KeepInside { get; set; }

        public MapPainter(CrewStation station, MapOverlay overlay)
        {
            _station = station;
            _overlay = overlay;
            _navigator = station.GetComponent<AutoNavigator>();
            _gunner = station.GetComponent<AutoGunner>();
        }

        Vector2 At(Vector3 world) => _projection.WorldToView(world, _size.x / _size.y) * _size;

        Vector2 Target(Vector3 world)
        {
            var at = At(world);
            return KeepInside ? new Vector2(Mathf.Clamp(at.x, EdgeMargin, _size.x - EdgeMargin), Mathf.Clamp(at.y, EdgeMargin, _size.y - EdgeMargin)) : at;
        }

        /// <param name="scale">Size of lines and symbols.</param>
        public void Draw(MapProjection projection, Vector2 size, float scale)
        {
            (_projection, _size, _scale) = (projection, size, scale);
            _overlay.Clear();
            var tank = At(_station.transform.position);
            DrawCover();
            DrawRoute(tank);
            DrawOffer(tank);
            DrawSearchArea();
            DrawPursuit();
            DrawLesson();
            foreach (var wreck in BattleRegistry.Active.Wrecks)
                if (wreck) _overlay.Diamond(At(wreck.position), 7 * scale, Wreck);
            DrawTargets(tank);
            var forward = _station.transform.forward;
            _overlay.Arrow(tank, new Vector2(forward.x, forward.z), 14 * scale, Own);
        }

        /// <summary>Which way the periscope looks and how much of the land it takes in.</summary>
        public void DrawView(Vector3 direction, float fieldOfViewDeg, float length)
        {
            var tank = At(_station.transform.position);
            var ahead = new Vector2(direction.x, direction.z).normalized * length;
            foreach (var side in new[] { -.5f, .5f })
                _overlay.Line(tank, tank + (Vector2)(Quaternion.Euler(0, 0, side * fieldOfViewDeg) * ahead), 2 * _scale, new Color(1, 1, 1, .7f));
        }

        void DrawCover()
        {
            foreach (var cover in LowCover.All)
            {
                Vector3 middle = cover.transform.position, side = cover.transform.right * (cover.Length / 2);
                _overlay.Line(At(middle - side), At(middle + side), 4 * _scale, CoverColor);
            }
        }

        void DrawRoute(Vector2 previous)
        {
            foreach (var point in _station.Orders.Route)
            {
                var next = At(point);
                _overlay.Line(previous, next, 3 * _scale, RouteColor);
                _overlay.Diamond(next, 7 * _scale, RouteColor);
                previous = next;
            }
        }

        void DrawTargets(Vector2 tank)
        {
            Remembered.Clear();
            Shown.Clear();
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (!_navigator.Remembers(target.Id) || _navigator.LastSeen(target.Id) is not { } place) continue;
                Remembered.Add(target.Id);
                if (_station.Marks.IsMarked(target.Id)) _overlay.Diamond(Target(place), 13 * _scale, new Color(Marked.r, Marked.g, Marked.b, .45f));
                _overlay.Diamond(Target(place), 9 * _scale, new Color(Enemy.r, Enemy.g, Enemy.b, .45f));
            }
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (!_navigator.IsSpotted(target.Id)) continue;
                Shown.Add(target.Id);
                var at = Target(target.AimPoint);
                if (target.Id == _gunner.CurrentTarget) _overlay.Line(tank, at, 2 * _scale, new Color(Marked.r, Marked.g, Marked.b, .55f));
                if (target.Velocity.magnitude > MovingMetresPerSecond) // where it will be in a moment
                    _overlay.Line(at, Target(target.AimPoint + target.Velocity * HeadingSeconds), 3 * _scale, Enemy);
                if (_navigator.PreciseAim.Has(target.Id)) _overlay.Diamond(at, 20 * _scale, Color.white);
                if (_station.Marks.IsMarked(target.Id)) _overlay.Diamond(at, 15 * _scale, Marked);
                _overlay.Diamond(at, 10 * _scale, Enemy);
            }
        }

        /// <summary>The road the target has taken and where it will stop next.</summary>
        void DrawPursuit()
        {
            const float dash = 10, gap = 12;
            if (!_director || _director.Pursuit is not { } pursuit || !pursuit || !_director.MainTank.Alive) return;
            Vector2? from = null;
            foreach (var point in pursuit.Road)
            {
                var to = At(point);
                if (from is { } start)
                    for (float at = 0, length = Vector2.Distance(start, to); at < length; at += (dash + gap) * _scale)
                        _overlay.Line(Vector2.Lerp(start, to, at / length), Vector2.Lerp(start, to, Mathf.Min(1, (at + dash * _scale) / length)), 3 * _scale, Enemy);
                from = to;
            }
            if (from is { } end) _overlay.Diamond(end, 8 * _scale, new Color(Enemy.r, Enemy.g, Enemy.b, .6f));
        }

        void DrawLesson()
        {
            if (!_lesson) _lesson = Object.FindAnyObjectByType<LessonDirector>();
            if (!_lesson || !_lesson.Lesson || _lesson.Goal is not { } goal) return;
            _overlay.Diamond(Target(goal), 13 * _scale, Color.black);
            _overlay.Diamond(Target(goal), 10 * _scale, Marked);
        }

        void DrawSearchArea()
        {
            const int sides = 48;
            if (!_director) _director = Object.FindAnyObjectByType<MissionDirector>();
            if (!_director || _director.SearchArea is not { } area || !_director.Site || !_director.Site.Alive || _navigator.IsSpotted(_director.Site.Id)) return;
            var previous = At(area.centre + Vector3.forward * area.radius);
            for (var i = 1; i <= sides; i++)
            {
                var next = At(area.centre + Quaternion.Euler(0, 360f * i / sides, 0) * Vector3.forward * area.radius);
                if (i % 2 == 0) _overlay.Line(previous, next, 3 * _scale, Enemy);
                previous = next;
            }
        }

        void DrawOffer(Vector2 from)
        {
            const float dash = 14, gap = 10;
            ShowsOffer = _station.TryGetComponent<RouteOffer>(out var offer) && offer.Points.Count > 0;
            if (!ShowsOffer) return;
            foreach (var point in offer.Points)
            {
                var to = At(point);
                var way = (to - from).normalized;
                var length = Vector2.Distance(from, to);
                for (var at = 0f; at < length; at += (dash + gap) * _scale)
                    _overlay.Line(from + way * at, from + way * Mathf.Min(length, at + dash * _scale), 3 * _scale, SafeColor);
                from = to;
            }
            _overlay.Diamond(from, 7 * _scale, SafeColor);
        }
    }
}
