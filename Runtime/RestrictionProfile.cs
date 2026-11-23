using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Reusable ScriptableObject configuration describing which channels an external
    /// source blocks and which channels it interrupts when applied. The profile contains
    /// configuration only; all runtime state and event subscriptions belong to a coordinator.
    /// </summary>
    [CreateAssetMenu(
        fileName = "NewRestrictionProfile",
        menuName = "LOGIYGames/Gameplay/Restrictions/Profile",
        order = 1)]
    public sealed class RestrictionProfile : ScriptableObject
    {
        [SerializeField]
        [Tooltip("Channels that remain blocked for the lifetime of the returned handle.")]
        private RestrictionChannel[] blockedChannels = new RestrictionChannel[0];

        [SerializeField]
        [Tooltip("Channels that receive a one-time interruption signal whenever this profile is applied.")]
        private RestrictionChannel[] interruptedChannels = new RestrictionChannel[0];

        /// <summary>
        /// Gets the channels that stay blocked until the restriction handle is disposed.
        /// Null entries are ignored by the coordinator.
        /// </summary>
        public RestrictionChannel[] BlockedChannels
        {
            get { return blockedChannels; }
        }

        /// <summary>
        /// Gets the channels that receive an interruption signal each time this profile is applied.
        /// Interruption does not create a persistent block by itself. Null entries are ignored.
        /// </summary>
        public RestrictionChannel[] InterruptedChannels
        {
            get { return interruptedChannels; }
        }
    }
}
