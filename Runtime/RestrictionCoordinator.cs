using System;
using System.Collections.Generic;
using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Maintains restriction state and dispatches restriction events for one actor.
    /// Add one coordinator to each character or AI that needs restriction coordination.
    /// Channel ScriptableObjects are shared identifiers; all event subscriptions and
    /// runtime state are local to this coordinator instance.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RestrictionCoordinator : MonoBehaviour
    {
        private readonly Dictionary<RestrictionChannel, int> blockCounts =
            new Dictionary<RestrictionChannel, int>();

        private readonly Dictionary<RestrictionChannel, RestrictionChannelEvents> channelEvents =
            new Dictionary<RestrictionChannel, RestrictionChannelEvents>();

        private readonly Dictionary<long, RestrictionHandle> activeHandles =
            new Dictionary<long, RestrictionHandle>();

        private readonly Queue<PendingNotification> pendingNotifications =
            new Queue<PendingNotification>();

        private bool isDispatchingNotifications;
        private bool isDestroyed;
        private long nextHandleId;

        /// <summary>
        /// Gets the number of currently active restriction handles.
        /// Handles that only send interruption notifications are included.
        /// </summary>
        public int ActiveHandleCount
        {
            get { return activeHandles.Count; }
        }

        /// <summary>
        /// Gets this coordinator's event stream for the supplied channel asset.
        /// The returned stream is local to this coordinator. Calling this method on
        /// another actor with the same asset returns a different event stream.
        /// Call this method to subscribe before checking <see cref="IsBlocked"/> so
        /// a subscriber cannot miss an already active restriction transition.
        /// </summary>
        /// <param name="channel">The shared ScriptableObject identifying the restriction category.</param>
        /// <returns>The event stream owned by this coordinator for the supplied channel.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown after this coordinator has been destroyed.</exception>
        public RestrictionChannelEvents GetChannelEvents(RestrictionChannel channel)
        {
            if (channel == null)
                throw new ArgumentNullException(nameof(channel));

            if (isDestroyed)
                throw new InvalidOperationException("A destroyed RestrictionCoordinator cannot provide event streams.");

            RestrictionChannelEvents events;
            if (!channelEvents.TryGetValue(channel, out events))
            {
                events = new RestrictionChannelEvents(channel);
                channelEvents.Add(channel, events);
            }

            return events;
        }

        /// <summary>
        /// Applies a restriction profile to this actor and returns a handle controlling
        /// its lifetime. The profile is applied regardless of the actor's current state,
        /// allowing external effects such as stun or death to be applied at any time.
        /// </summary>
        /// <param name="profile">The restriction profile to apply.</param>
        /// <param name="source">Optional source object, usually the effect or system applying the profile.</param>
        /// <returns>A handle that must be disposed when this restriction ends.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="profile"/> is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when this coordinator is disabled or destroyed.</exception>
        public RestrictionHandle Apply(RestrictionProfile profile, object source = null)
        {
            if (profile == null)
                throw new ArgumentNullException(nameof(profile));

            if (!isActiveAndEnabled || isDestroyed)
            {
                throw new InvalidOperationException(
                    "Restrictions can only be applied while the RestrictionCoordinator is active and enabled.");
            }

            RestrictionChannel[] blockedSnapshot = GetUniqueChannels(profile.BlockedChannels);
            RestrictionChannel[] interruptedSnapshot = GetUniqueChannels(profile.InterruptedChannels);

            long handleId = ++nextHandleId;
            RestrictionHandle handle = new RestrictionHandle(
                this,
                handleId,
                profile,
                source,
                blockedSnapshot);

            activeHandles.Add(handleId, handle);

            List<RestrictionChannel> newlyBlocked = new List<RestrictionChannel>();
            for (int i = 0; i < blockedSnapshot.Length; i++)
            {
                RestrictionChannel channel = blockedSnapshot[i];
                int currentCount;
                blockCounts.TryGetValue(channel, out currentCount);
                blockCounts[channel] = currentCount + 1;

                if (currentCount == 0)
                    newlyBlocked.Add(channel);
            }

            // Interruption is a pulse and is queued before persistent blocked transitions.
            // State has already been updated, so callbacks can query IsBlocked safely.
            for (int i = 0; i < interruptedSnapshot.Length; i++)
            {
                RestrictionChannel channel = interruptedSnapshot[i];
                EnqueueNotification(
                    NotificationType.Interrupted,
                    CreateEvent(channel, profile, source, handleId, false));
            }

            // Notify only on the aggregate 0 -> 1 transition.
            for (int i = 0; i < newlyBlocked.Count; i++)
            {
                RestrictionChannel channel = newlyBlocked[i];
                EnqueueNotification(
                    NotificationType.Blocked,
                    CreateEvent(channel, profile, source, handleId, false));
            }

            DispatchPendingNotifications();
            return handle;
        }

        /// <summary>
        /// Determines whether this actor currently has at least one active handle blocking
        /// the supplied channel.
        /// </summary>
        /// <param name="channel">The channel to query.</param>
        /// <returns>True when one or more active handles block the channel.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is null.</exception>
        public bool IsBlocked(RestrictionChannel channel)
        {
            return GetBlockCount(channel) > 0;
        }

        /// <summary>
        /// Gets the number of active handles currently blocking the supplied channel.
        /// This is primarily useful for diagnostics; most systems should use <see cref="IsBlocked"/>.
        /// </summary>
        /// <param name="channel">The channel to query.</param>
        /// <returns>The number of active handles blocking the channel.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="channel"/> is null.</exception>
        public int GetBlockCount(RestrictionChannel channel)
        {
            if (channel == null)
                throw new ArgumentNullException(nameof(channel));

            int count;
            return blockCounts.TryGetValue(channel, out count) ? count : 0;
        }

        /// <summary>
        /// Releases every active restriction handle and invalidates their references.
        /// Each channel that was blocked receives one <c>OnUnblocked</c> notification.
        /// Active handles are also cleared automatically when this component is disabled
        /// or destroyed. Event subscriptions remain available while the component is
        /// merely disabled, so subscribers can receive the reset notification and the
        /// same coordinator instance can be enabled again.
        /// </summary>
        public void ClearAll()
        {
            if (activeHandles.Count == 0)
            {
                blockCounts.Clear();
                return;
            }

            List<RestrictionChannel> channelsToUnblock = new List<RestrictionChannel>(blockCounts.Keys);

            foreach (KeyValuePair<long, RestrictionHandle> pair in activeHandles)
                pair.Value.Invalidate();

            activeHandles.Clear();
            blockCounts.Clear();

            for (int i = 0; i < channelsToUnblock.Count; i++)
            {
                RestrictionChannel channel = channelsToUnblock[i];
                if (channel != null)
                {
                    EnqueueNotification(
                        NotificationType.Unblocked,
                        CreateEvent(channel, null, null, 0, true));
                }
            }

            DispatchPendingNotifications();
        }

        /// <summary>
        /// Releases the specified active handle and updates aggregate channel block counts.
        /// This method is called by <see cref="RestrictionHandle.Dispose"/>.
        /// </summary>
        /// <param name="handle">The handle to release.</param>
        internal void Release(RestrictionHandle handle)
        {
            if (handle == null || !handle.IsActive)
                return;

            if (!activeHandles.Remove(handle.Id))
            {
                handle.Invalidate();
                return;
            }

            RestrictionProfile profile = handle.Profile;
            object source = handle.Source;
            long handleId = handle.Id;
            RestrictionChannel[] channels = handle.GetBlockedChannelSnapshot();
            handle.Invalidate();

            List<RestrictionChannel> newlyUnblocked = new List<RestrictionChannel>();
            for (int i = 0; i < channels.Length; i++)
            {
                RestrictionChannel channel = channels[i];
                if (channel == null)
                    continue;

                int currentCount;
                if (!blockCounts.TryGetValue(channel, out currentCount))
                    continue;

                if (currentCount <= 1)
                {
                    blockCounts.Remove(channel);
                    newlyUnblocked.Add(channel);
                }
                else
                {
                    blockCounts[channel] = currentCount - 1;
                }
            }

            // Update every count before dispatch so callbacks observe a consistent state.
            for (int i = 0; i < newlyUnblocked.Count; i++)
            {
                RestrictionChannel channel = newlyUnblocked[i];
                EnqueueNotification(
                    NotificationType.Unblocked,
                    CreateEvent(channel, profile, source, handleId, false));
            }

            DispatchPendingNotifications();
        }

        private void EnqueueNotification(NotificationType type, RestrictionEvent restrictionEvent)
        {
            RestrictionChannelEvents events = GetChannelEvents(restrictionEvent.Channel);
            pendingNotifications.Enqueue(new PendingNotification(type, events, restrictionEvent));
        }

        private void DispatchPendingNotifications()
        {
            // Serialize re-entrant changes. If a listener applies or disposes a handle
            // during a callback, new notifications are appended and dispatched after
            // the current queued notifications in transition order.
            if (isDispatchingNotifications)
                return;

            isDispatchingNotifications = true;
            try
            {
                while (pendingNotifications.Count > 0)
                {
                    PendingNotification notification = pendingNotifications.Dequeue();
                    if (notification.Events == null)
                        continue;

                    switch (notification.Type)
                    {
                        case NotificationType.Blocked:
                            notification.Events.RaiseBlocked(notification.Event, this);
                            break;
                        case NotificationType.Unblocked:
                            notification.Events.RaiseUnblocked(notification.Event, this);
                            break;
                        case NotificationType.Interrupted:
                            notification.Events.RaiseInterrupted(notification.Event, this);
                            break;
                    }
                }
            }
            finally
            {
                isDispatchingNotifications = false;
            }
        }

        private static RestrictionEvent CreateEvent(
            RestrictionChannel channel,
            RestrictionProfile profile,
            object source,
            long handleId,
            bool isReset)
        {
            return new RestrictionEvent(
                channel,
                profile,
                source,
                handleId,
                isReset);
        }

        private static RestrictionChannel[] GetUniqueChannels(RestrictionChannel[] channels)
        {
            if (channels == null || channels.Length == 0)
                return new RestrictionChannel[0];

            List<RestrictionChannel> result = new List<RestrictionChannel>(channels.Length);
            HashSet<RestrictionChannel> seen = new HashSet<RestrictionChannel>();

            for (int i = 0; i < channels.Length; i++)
            {
                RestrictionChannel channel = channels[i];
                if (channel != null && seen.Add(channel))
                    result.Add(channel);
            }

            return result.ToArray();
        }

        private void OnDisable()
        {
            ClearAll();
        }

        private void OnDestroy()
        {
            ClearAll();
            isDestroyed = true;

            foreach (KeyValuePair<RestrictionChannel, RestrictionChannelEvents> pair in channelEvents)
                pair.Value.ClearSubscribers();

            channelEvents.Clear();
        }

        private enum NotificationType
        {
            Blocked,
            Unblocked,
            Interrupted
        }

        private readonly struct PendingNotification
        {
            public readonly NotificationType Type;
            public readonly RestrictionChannelEvents Events;
            public readonly RestrictionEvent Event;

            public PendingNotification(
                NotificationType type,
                RestrictionChannelEvents events,
                RestrictionEvent restrictionEvent)
            {
                Type = type;
                Events = events;
                Event = restrictionEvent;
            }
        }
    }
}
