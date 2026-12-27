using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class RouteOfferTests : EnemyTest
    {
        static readonly Vector3[] Safe = { new(-60, 0, 40), new(-60, 0, 160), new(0, 0, 220) };
        RouteOffer Offer => Station.GetComponent<RouteOffer>();
        readonly List<string> _said = new();

        IEnumerator Mission(params Vector3[] route)
        {
            yield return Field(CrewRole.Navigator); _said.Clear(); Station.Announced += _said.Add; var mission = ScriptableObject.CreateInstance<MissionDefinition>(); mission.Goal = MissionGoal.HoldBridge; mission.SafeRoute = route; Track(new GameObject("Director")).AddComponent<MissionDirector>().Begin(mission, Health, null); yield return Seconds(4); yield return Frame();
        }

        [UnityTest] public IEnumerator Navigator_offers_and_G_accepts()
        {
            yield return Mission(Safe); CollectionAssert.AreEqual(Safe, Offer.Points); CollectionAssert.Contains(_said, "Navigátor navrhuje bezpečnou trasu, v mapě ji G přijme"); Assert.IsTrue(Station.GetComponent<MapView>().ShowsOffer);
            yield return Tap(Keys.gKey); Assert.AreEqual(3, Station.Orders.Route.Count); Assert.Less(Flat(Station.Orders.Route[2], Safe[2]), 3); yield return Frame(); Assert.IsEmpty(Offer.Points); Assert.IsFalse(Station.GetComponent<MapView>().ShowsOffer); yield return Tap(Keys.gKey); Assert.AreEqual(3, Station.Orders.Route.Count, "not twice");
        }

        [UnityTest] public IEnumerator Own_route_hides_the_offer_and_clearing_it_brings_it_back()
        { yield return Mission(Safe); Station.GetComponent<AutoDriver>().TryAddWaypoint(new Vector3(50, 0, 50)); Assert.IsEmpty(Offer.Points); yield return Tap(Keys.spaceKey); Assert.AreEqual(3, Offer.Points.Count); }

        [UnityTest] public IEnumerator Offer_goes_on_from_where_the_tank_is_and_ends_at_the_goal()
        {
            yield return Mission(Safe); void Move(Vector3 to) { Tank.transform.position = to; Tank.GetComponent<Rigidbody>().position = to; }
            Move(new Vector3(-60, .1f, 100)); yield return Seconds(.1f); CollectionAssert.AreEqual(new[] { Safe[1], Safe[2] }, Offer.Points); Move(new Vector3(0, .1f, 200)); yield return Seconds(.1f); Assert.IsEmpty(Offer.Points);
        }

        [UnityTest] public IEnumerator Without_an_offer_the_key_does_nothing()
        { yield return Mission(); Assert.IsNull(Offer); yield return Tap(Keys.gKey); Assert.AreEqual(DriveOrderKind.None, Station.Orders.Kind); Assert.IsEmpty(_said); }
    }
}
