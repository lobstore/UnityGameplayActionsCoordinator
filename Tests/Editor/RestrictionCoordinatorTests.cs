using System;
using System.Collections.Generic;
using System.Reflection;
using LOGIYGames.Core.Gameplay.Restrictions;
using NUnit.Framework;
using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions.Tests
{
    public sealed class RestrictionCoordinatorTests
    {
        private GameObject actorObject;
        private RestrictionCoordinator coordinator;
        private RestrictionChannel channel;
        private RestrictionChannel interruptChannel;
        private RestrictionProfile profile;

        [SetUp]
        public void SetUp()
        {
            actorObject = new GameObject("RestrictionCoordinatorTests.Actor");
            coordinator = actorObject.AddComponent<RestrictionCoordinator>();
            channel = ScriptableObject.CreateInstance<RestrictionChannel>();
            interruptChannel = ScriptableObject.CreateInstance<RestrictionChannel>();
            profile = ScriptableObject.CreateInstance<RestrictionProfile>();
            SetProfileChannels(profile, new[] { channel }, new[] { interruptChannel });
        }

        [TearDown]
        public void TearDown()
        {
            if (actorObject != null)
                UnityEngine.Object.DestroyImmediate(actorObject);
            if (channel != null)
                UnityEngine.Object.DestroyImmediate(channel);
            if (interruptChannel != null)
                UnityEngine.Object.DestroyImmediate(interruptChannel);
            if (profile != null)
                UnityEngine.Object.DestroyImmediate(profile);
        }

        [Test]
        public void GetChannelEventsReturnsTheSameStreamForTheSameCoordinatorAndAsset()
        {
            RestrictionChannelEvents first = coordinator.GetChannelEvents(channel);
            RestrictionChannelEvents second = coordinator.GetChannelEvents(channel);

            Assert.That(second, Is.SameAs(first));
        }

        [Test]
        public void SharedChannelAssetHasIndependentEventStreamsForDifferentActors()
        {
            GameObject secondActorObject = new GameObject("RestrictionCoordinatorTests.SecondActor");
            RestrictionCoordinator secondCoordinator = secondActorObject.AddComponent<RestrictionCoordinator>();

            try
            {
                RestrictionChannelEvents firstActorEvents = coordinator.GetChannelEvents(channel);
                RestrictionChannelEvents secondActorEvents = secondCoordinator.GetChannelEvents(channel);

                Assert.That(firstActorEvents, Is.Not.SameAs(secondActorEvents));

                int firstActorNotifications = 0;
                int secondActorNotifications = 0;
                firstActorEvents.OnBlocked += _ => firstActorNotifications++;
                secondActorEvents.OnBlocked += _ => secondActorNotifications++;

                RestrictionHandle secondHandle = secondCoordinator.Apply(profile);
                Assert.That(firstActorNotifications, Is.EqualTo(0));
                Assert.That(secondActorNotifications, Is.EqualTo(1));
                secondHandle.Dispose();

                RestrictionHandle firstHandle = coordinator.Apply(profile);
                Assert.That(firstActorNotifications, Is.EqualTo(1));
                Assert.That(secondActorNotifications, Is.EqualTo(1));
                firstHandle.Dispose();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(secondActorObject);
            }
        }

        [Test]
        public void BlockedAndUnblockedAreRaisedOnlyOnAggregateStateTransitions()
        {
            RestrictionChannelEvents events = coordinator.GetChannelEvents(channel);
            int blockedCount = 0;
            int unblockedCount = 0;
            events.OnBlocked += _ => blockedCount++;
            events.OnUnblocked += _ => unblockedCount++;

            RestrictionHandle first = coordinator.Apply(profile);
            RestrictionHandle second = coordinator.Apply(profile);

            Assert.That(blockedCount, Is.EqualTo(1));
            Assert.That(coordinator.GetBlockCount(channel), Is.EqualTo(2));

            first.Dispose();
            Assert.That(unblockedCount, Is.EqualTo(0));
            Assert.That(coordinator.IsBlocked(channel), Is.True);

            second.Dispose();
            Assert.That(unblockedCount, Is.EqualTo(1));
            Assert.That(coordinator.IsBlocked(channel), Is.False);
        }

        [Test]
        public void InterruptedIsRaisedForEveryApplication()
        {
            RestrictionChannelEvents events = coordinator.GetChannelEvents(interruptChannel);
            int interruptedCount = 0;
            events.OnInterrupted += _ => interruptedCount++;

            RestrictionHandle first = coordinator.Apply(profile);
            RestrictionHandle second = coordinator.Apply(profile);

            Assert.That(interruptedCount, Is.EqualTo(2));
            first.Dispose();
            second.Dispose();
        }

        [Test]
        public void InterruptOnlyProfileDoesNotBlockTheChannel()
        {
            RestrictionProfile interruptOnly = ScriptableObject.CreateInstance<RestrictionProfile>();
            SetProfileChannels(interruptOnly, new RestrictionChannel[0], new[] { interruptChannel });

            try
            {
                RestrictionHandle handle = coordinator.Apply(interruptOnly);
                Assert.That(coordinator.IsBlocked(channel), Is.False);
                Assert.That(handle.IsActive, Is.True);
                handle.Dispose();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(interruptOnly);
            }
        }

        [Test]
        public void EventContainsChannelProfileSourceAndHandleIdButNoCoordinatorReference()
        {
            RestrictionChannelEvents events = coordinator.GetChannelEvents(channel);
            object source = new object();
            RestrictionEvent received = default(RestrictionEvent);
            events.OnBlocked += e => received = e;

            RestrictionHandle handle = coordinator.Apply(profile, source);

            Assert.That(received.Channel, Is.SameAs(channel));
            Assert.That(received.Profile, Is.SameAs(profile));
            Assert.That(received.Source, Is.SameAs(source));
            Assert.That(received.HandleId, Is.EqualTo(handle.Id));
            handle.Dispose();
        }

        [Test]
        public void ReentrantClearAllKeepsNotificationTransitionOrder()
        {
            RestrictionChannelEvents interruptEvents = coordinator.GetChannelEvents(interruptChannel);
            RestrictionChannelEvents blockedEvents = coordinator.GetChannelEvents(channel);
            List<string> notifications = new List<string>();

            interruptEvents.OnInterrupted += _ =>
            {
                notifications.Add("Interrupted");
                coordinator.ClearAll();
            };
            blockedEvents.OnBlocked += _ => notifications.Add("Blocked");
            blockedEvents.OnUnblocked += _ => notifications.Add("Unblocked");

            RestrictionHandle handle = coordinator.Apply(profile);

            CollectionAssert.AreEqual(
                new[] { "Interrupted", "Blocked", "Unblocked" },
                notifications);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(coordinator.IsBlocked(channel), Is.False);
        }

        [Test]
        public void HandleDisposeIsIdempotent()
        {
            RestrictionHandle handle = coordinator.Apply(profile);
            handle.Dispose();
            handle.Dispose();

            Assert.That(handle.IsActive, Is.False);
            Assert.That(coordinator.ActiveHandleCount, Is.EqualTo(0));
            Assert.That(coordinator.IsBlocked(channel), Is.False);
        }

        [Test]
        public void DisablingCoordinatorClearsHandlesAndPublishesUnblockedLocally()
        {
            RestrictionChannelEvents events = coordinator.GetChannelEvents(channel);
            int unblockedCount = 0;
            bool wasReset = false;
            events.OnUnblocked += e =>
            {
                unblockedCount++;
                wasReset = e.IsReset;
            };

            RestrictionHandle handle = coordinator.Apply(profile);
            actorObject.SetActive(false);

            Assert.That(unblockedCount, Is.EqualTo(1));
            Assert.That(wasReset, Is.True);
            Assert.That(handle.IsActive, Is.False);
            Assert.That(coordinator.ActiveHandleCount, Is.EqualTo(0));
        }

        [Test]
        public void SubscribingAfterBlockCanSynchronizeFromCurrentState()
        {
            RestrictionHandle handle = coordinator.Apply(profile);
            RestrictionChannelEvents events = coordinator.GetChannelEvents(channel);
            bool restricted = false;
            events.OnBlocked += _ => restricted = true;
            events.OnUnblocked += _ => restricted = false;

            restricted = coordinator.IsBlocked(channel);
            Assert.That(restricted, Is.True);

            handle.Dispose();
            Assert.That(restricted, Is.False);
        }

        private static void SetProfileChannels(
            RestrictionProfile target,
            RestrictionChannel[] blocked,
            RestrictionChannel[] interrupted)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(RestrictionProfile).GetField("blockedChannels", flags).SetValue(target, blocked);
            typeof(RestrictionProfile).GetField("interruptedChannels", flags).SetValue(target, interrupted);
        }
    }
}
