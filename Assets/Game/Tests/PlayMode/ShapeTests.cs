using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TankDestroyer.Tests
{
    public class ShapeTests : PlayTest
    {
        RectTransform Screen() { var canvas = Track(new GameObject("Canvas")).AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; return (RectTransform)canvas.transform; }
        static readonly Vector2[] Square = { new(-10, -10), new(-10, 10), new(10, 10), new(10, -10) };

        static void Show(TankPicture picture, PartStatus engine = PartStatus.Ok, float left = 1, float yaw = 0) => picture.Show(z => z == ArmorZone.HullLeft ? left : 1, p => p == VehiclePart.Engine ? engine : PartStatus.Ok, true, yaw);

        [UnityTest] public IEnumerator Healthy_tank_is_only_an_outline()
        {
            var picture = new TankPicture(Screen(), Vector2.one / 2, Vector2.zero, 1); Show(picture); yield return null;
            foreach (VehiclePart part in Enum.GetValues(typeof(VehiclePart))) Assert.Less(picture.FillOf(part).maxColorComponent, .3f, part.ToString()); foreach (ArmorZone zone in Enum.GetValues(typeof(ArmorZone))) Assert.Less(picture.FillOf(zone).maxColorComponent, .3f, zone.ToString());
        }

        [UnityTest] public IEnumerator Damaged_part_is_filled_with_its_colour()
        {
            var picture = new TankPicture(Screen(), Vector2.one / 2, Vector2.zero, 1); Show(picture, PartStatus.Damaged, .7f); yield return null; Assert.AreEqual(Ui.Warn, picture.FillOf(VehiclePart.Engine)); Assert.AreEqual(Ui.Warn, picture.FillOf(ArmorZone.HullLeft));
            Show(picture, PartStatus.Disabled, .5f); Assert.AreEqual(Ui.Bad, picture.FillOf(VehiclePart.Engine)); Assert.AreEqual(Ui.Bad, picture.FillOf(ArmorZone.HullLeft)); Assert.Less(picture.FillOf(ArmorZone.HullRight).maxColorComponent, .3f); Show(picture); Assert.Less(picture.FillOf(VehiclePart.Engine).maxColorComponent, .3f);
        }

        [UnityTest] public IEnumerator Nothing_is_drawn_again_when_nothing_changes()
        {
            var screen = Screen(); var picture = new TankPicture(screen, Vector2.one / 2, Vector2.zero, 1); Show(picture); yield return null; var drawn = new System.Collections.Generic.HashSet<ShapeGraphic>(); foreach (var shape in screen.GetComponentsInChildren<ShapeGraphic>()) shape.RegisterDirtyVerticesCallback(() => drawn.Add(shape));
            Show(picture, yaw: 30); Assert.IsEmpty(drawn); Show(picture, PartStatus.Damaged, yaw: 30); Assert.AreEqual(1, drawn.Count);
        }

        [UnityTest] public IEnumerator Edges_are_soft()
        {
            var shape = Ui.Shape("Shape", Screen(), Vector2.one / 2, Vector2.zero, Vector2.one * 20); shape.Fill(Color.red, Square); yield return null;
            using var mesh = new VertexHelper(); shape.Build(mesh); var vertices = new System.Collections.Generic.List<UIVertex>(); mesh.GetUIVertexStream(vertices);
            var outside = vertices.Where(v => v.color.a == 0).ToArray(); var inside = vertices.Where(v => v.color.a == 255).ToArray(); Assert.IsNotEmpty(outside); Assert.AreEqual(vertices.Count, outside.Length + inside.Length); Assert.AreEqual(10.5f, outside.Max(v => v.position.x), .01f); Assert.AreEqual(9.5f, inside.Max(v => v.position.x), .01f);
        }

        [UnityTest] public IEnumerator Either_winding_and_every_shape_has_a_mesh()
        {
            var shape = Ui.Shape("Shape", Screen(), Vector2.one / 2, Vector2.zero, Vector2.one * 20); yield return null;
            float Widest(Action draw) { shape.Clear(); draw(); using var mesh = new VertexHelper(); shape.Build(mesh); var v = new System.Collections.Generic.List<UIVertex>(); mesh.GetUIVertexStream(v); Assert.IsTrue(v.All(p => !float.IsNaN(p.position.x + p.position.y))); return v.Where(p => p.color.a == 255).Max(p => p.position.x); }
            Assert.AreEqual(9.5f, Widest(() => shape.Fill(Color.red, Square.Reverse().ToArray())), .01f); Assert.AreEqual(10.5f, Widest(() => shape.Line(Color.red, 2, true, Square)), .01f); Assert.AreEqual(50.5f, Widest(() => shape.Arc(Color.red, 50, 2, 0, 90)), .1f); Assert.Less(Widest(() => shape.Arc(Color.red, 50, 2, -90, 0)), 1.5f, "zero is up, clockwise");
            foreach (var type in AmmoBar.Shown) Assert.Greater(Widest(() => Icons.Shell(shape, type, Color.red)), 15, type.ToString());
        }

        [UnityTest] public IEnumerator Only_the_shape_takes_the_mouse()
        {
            var shape = Ui.Shape("Shape", Screen(), Vector2.one / 2, Vector2.zero, Vector2.one * 20); shape.Fill(Color.red, new Vector2(-10, -10), new Vector2(0, 10), new Vector2(10, -10)); yield return null; Vector2 At(float x, float y) => shape.rectTransform.TransformPoint(new Vector3(x, y));
            Assert.IsTrue(shape.IsRaycastLocationValid(At(0, 0), null)); Assert.IsFalse(shape.IsRaycastLocationValid(At(-9, 9), null));
        }
    }
}
