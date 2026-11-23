using System;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Represents one application of a <see cref="RestrictionProfile"/>.
    /// Dispose the handle when the effect or system that applied the restriction ends.
    /// Handles are idempotent and are invalidated automatically when their coordinator
    /// is cleared, disabled or destroyed.
    /// </summary>
    public sealed class RestrictionHandle : IDisposable
    {
        private RestrictionCoordinator coordinator;
        private readonly RestrictionChannel[] blockedChannels;

        /// <summary>
        /// Gets the unique identifier of this application within its coordinator instance.
        /// </summary>
        public long Id { get; private set; }

        /// <summary>
        /// Gets the profile used to create this handle.
        /// </summary>
        public RestrictionProfile Profile { get; private set; }

        /// <summary>
        /// Gets the optional object that applied this restriction.
        /// </summary>
        public object Source { get; private set; }

        /// <summary>
        /// Gets whether this handle is still registered with its coordinator.
        /// </summary>
        public bool IsActive
        {
            get { return coordinator != null; }
        }

        internal RestrictionHandle(
            RestrictionCoordinator owner,
            long id,
            RestrictionProfile profile,
            object source,
            RestrictionChannel[] blockedChannelSnapshot)
        {
            coordinator = owner;
            Id = id;
            Profile = profile;
            Source = source;
            blockedChannels = blockedChannelSnapshot;
        }

        /// <summary>
        /// Releases the restriction represented by this handle.
        /// Calling Dispose more than once is safe. A channel receives <c>OnUnblocked</c>
        /// only when this was the final active handle blocking it.
        /// </summary>
        public void Dispose()
        {
            RestrictionCoordinator owner = coordinator;
            if (owner == null)
                return;

            owner.Release(this);
        }

        internal RestrictionChannel[] GetBlockedChannelSnapshot()
        {
            return blockedChannels;
        }

        internal void Invalidate()
        {
            coordinator = null;
        }
    }
}
