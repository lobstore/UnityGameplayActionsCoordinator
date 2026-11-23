using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Minimal example of a status effect applying and releasing a restriction profile.
    /// The profile can block channels and/or send one-time interruption notifications.
    /// </summary>
    public sealed class StunEffectExample : MonoBehaviour
    {
        [SerializeField] private RestrictionCoordinator coordinator;
        [SerializeField] private RestrictionProfile stunProfile;

        private RestrictionHandle stunHandle;

        /// <summary>
        /// Applies the configured stun profile. Repeated calls while this example's handle
        /// is active do not apply duplicate restrictions.
        /// </summary>
        public void ApplyStun()
        {
            if (stunHandle != null && stunHandle.IsActive)
                return;

            if (coordinator == null || stunProfile == null)
            {
                Debug.LogError("Assign a coordinator and a stun profile.", this);
                return;
            }

            stunHandle = coordinator.Apply(stunProfile, this);
        }

        /// <summary>
        /// Removes this stun application. A channel is announced as unblocked only when
        /// this was the final active handle blocking that channel for this actor.
        /// </summary>
        public void RemoveStun()
        {
            if (stunHandle == null)
                return;

            stunHandle.Dispose();
            stunHandle = null;
        }

        private void OnDisable()
        {
            RemoveStun();
        }
    }
}
