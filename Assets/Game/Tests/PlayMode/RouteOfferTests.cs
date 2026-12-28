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
            yield return Mission(Safe);
            Move(new Vector3(-60, .1f, 100)); yield return Seconds(.1f); CollectionAssert.AreEqual(new[] { Safe[1], Safe[2] }, Offer.Points); Move(new Vector3(0, .1f, 200)); yield return Seconds(.1f); Assert.IsEmpty(Offer.Points);
        }

        void Move(Vector3 to) { Tank.transform.position = to; Tank.GetComponent<Rigidbody>().position = to; }

        [UnityTest] public IEnumerator Offer_never_comes_back_after_the_arrival()
        { yield return Mission(Safe); Move(new Vector3(0, .1f, 215)); yield return Seconds(.1f); Assert.IsEmpty(Offer.Points); Move(new Vector3(150, .1f, 300)); yield return Seconds(.1f); Assert.IsEmpty(Offer.Points); }

        [UnityTest] public IEnumerator Offer_ends_when_the_tank_is_closer_to_the_goal_than_the_route_leads()
        {
            yield return Mission(Safe); Offer.Goal = new Vector3(300, 0, 300); Assert.AreEqual(3, Offer.Points.Count);
            Move(new Vector3(200, .1f, 150)); yield return Seconds(.1f); Assert.IsEmpty(Offer.Points); Move(new Vector3(0, .1f, 0)); yield return Seconds(.1f); Assert.IsEmpty(Offer.Points, "for good");
        }

        [UnityTest] public IEnumerator Offer_starts_from_the_nearest_part_of_the_way()
        { yield return Mission(new Vector3(-60, 0, 40), new Vector3(-60, 0, 160), new Vector3(100, 0, 160), new Vector3(100, 0, 500)); Move(new Vector3(90, .1f, 300)); yield return Seconds(.1f); CollectionAssert.AreEqual(new[] { new Vector3(100, 0, 500) }, Offer.Points); }

        [UnityTest] public IEnumerator Without_an_offer_the_key_does_nothing()
        { yield return Mission(); Assert.IsNull(Offer); yield return Tap(Keys.gKey); Assert.AreEqual(DriveOrderKind.None, Station.Orders.Kind); Assert.IsEmpty(_said); }
    }
}
