using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Example of a system reacting to an interruption signal from its actor-local channel.
    /// The owning system is responsible for cancelling its own operation safely.
    /// </summary>
    public sealed class InterruptionSubscriberExample : MonoBehaviour
    {
        [SerializeField] private RestrictionCoordinator coordinator;
        [SerializeField] private RestrictionChannel interruptionChannel;

        private RestrictionChannelEvents channelEvents;

        /// <summary>
        /// Subscribes to interruption notifications from this actor's local channel stream.
        /// </summary>
        private void OnEnable()
        {
            if (coordinator == null || interruptionChannel == null)
                return;

            channelEvents = coordinator.GetChannelEvents(interruptionChannel);
            channelEvents.OnInterrupted += HandleInterrupted;
        }

        /// <summary>
        /// Removes the local channel event subscription.
        /// </summary>
        private void OnDisable()
        {
            if (channelEvents == null)
                return;

            channelEvents.OnInterrupted -= HandleInterrupted;
            channelEvents = null;
        }

        private void HandleInterrupted(RestrictionEvent restrictionEvent)
        {
            CancelCurrentOperation();
        }

        private void CancelCurrentOperation()
        {
            // Stop this system's animation, coroutine, async operation, etc.
            Debug.Log("The current operation was interrupted.", this);
        }
    }
}
