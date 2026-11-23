using System;
using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Runtime event stream for a single <see cref="RestrictionChannel"/> on one
    /// <see cref="RestrictionCoordinator"/>. This object is created and owned by the
    /// coordinator; it is deliberately not stored on the shared ScriptableObject asset.
    /// </summary>
    public sealed class RestrictionChannelEvents
    {
        private readonly RestrictionChannel channel;

        /// <summary>
        /// Gets the ScriptableObject asset identifying this event stream's restriction category.
        /// </summary>
        public RestrictionChannel Channel
        {
            get { return channel; }
        }

        /// <summary>
        /// Raised when the first active restriction starts blocking this channel.
        /// Additional blockers do not raise this event until the channel becomes unblocked
        /// and is blocked again.
        /// </summary>
        public event Action<RestrictionEvent> OnBlocked;

        /// <summary>
        /// Raised when the last active restriction blocking this channel is released.
        /// </summary>
        public event Action<RestrictionEvent> OnUnblocked;

        /// <summary>
        /// Raised every time an applied profile requests interruption on this channel.
        /// This is a one-time signal and does not create a persistent block by itself.
        /// </summary>
        public event Action<RestrictionEvent> OnInterrupted;

        internal RestrictionChannelEvents(RestrictionChannel channel)
        {
            this.channel = channel;
        }

        internal void RaiseBlocked(RestrictionEvent restrictionEvent, UnityEngine.Object context)
        {
            InvokeSafely(OnBlocked, restrictionEvent, context);
        }

        internal void RaiseUnblocked(RestrictionEvent restrictionEvent, UnityEngine.Object context)
        {
            InvokeSafely(OnUnblocked, restrictionEvent, context);
        }

        internal void RaiseInterrupted(RestrictionEvent restrictionEvent, UnityEngine.Object context)
        {
            InvokeSafely(OnInterrupted, restrictionEvent, context);
        }

        internal void ClearSubscribers()
        {
            OnBlocked = null;
            OnUnblocked = null;
            OnInterrupted = null;
        }

        private static void InvokeSafely(
            Action<RestrictionEvent> listeners,
            RestrictionEvent restrictionEvent,
            UnityEngine.Object context)
        {
            if (listeners == null)
                return;

            Delegate[] invocationList = listeners.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                Action<RestrictionEvent> listener = (Action<RestrictionEvent>)invocationList[i];
                try
                {
                    listener.Invoke(restrictionEvent);
                }
                catch (Exception exception)
                {
                    // A failing subscriber must not prevent other systems from receiving
                    // this notification.
                    Debug.LogException(exception, context);
                }
            }
        }
    }
}
