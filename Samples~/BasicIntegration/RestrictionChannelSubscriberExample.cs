using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Example of a gameplay system subscribing to the local event stream for one actor.
    /// The RestrictionChannel asset is shared configuration, while the event stream returned
    /// by the coordinator belongs only to the coordinator on this actor.
    /// </summary>
    public sealed class RestrictionChannelSubscriberExample : MonoBehaviour
    {
        [SerializeField] private RestrictionCoordinator coordinator;
        [SerializeField] private RestrictionChannel channel;
        [SerializeField] private CanvasGroup[] uiGroups;

        private RestrictionChannelEvents channelEvents;

        /// <summary>
        /// Gets this coordinator's event stream, subscribes to state transitions and then
        /// synchronizes the initial state in case the channel was already blocked.
        /// </summary>
        private void OnEnable()
        {
            if (coordinator == null || channel == null)
                return;

            channelEvents = coordinator.GetChannelEvents(channel);
            channelEvents.OnBlocked += HandleBlocked;
            channelEvents.OnUnblocked += HandleUnblocked;

            SetRestricted(coordinator.IsBlocked(channel));
        }

        /// <summary>
        /// Removes subscriptions from this actor's local event stream.
        /// </summary>
        private void OnDisable()
        {
            if (channelEvents == null)
                return;

            channelEvents.OnBlocked -= HandleBlocked;
            channelEvents.OnUnblocked -= HandleUnblocked;
            channelEvents = null;
        }

        private void HandleBlocked(RestrictionEvent restrictionEvent)
        {
            SetRestricted(true);
        }

        private void HandleUnblocked(RestrictionEvent restrictionEvent)
        {
            SetRestricted(false);
        }

        private void SetRestricted(bool restricted)
        {
            if (uiGroups == null)
                return;

            for (int i = 0; i < uiGroups.Length; i++)
            {
                CanvasGroup group = uiGroups[i];
                if (group == null)
                    continue;

                group.alpha = restricted ? 0f : 1f;
                group.interactable = !restricted;
                group.blocksRaycasts = !restricted;
            }
        }
    }
}
