using UnityEngine;

namespace LOGIYGames.Core.Gameplay.Restrictions
{
    /// <summary>
    /// Identifies one restriction category, such as Movement, Interaction or Building.
    /// This asset contains configuration identity only; it does not store runtime events
    /// or actor state. Each <see cref="RestrictionCoordinator"/> creates its own local
    /// event stream for a channel asset.
    /// </summary>
    [CreateAssetMenu(
        fileName = "NewRestrictionChannel",
        menuName = "LOGIYGames/Gameplay/Restrictions/Channel",
        order = 0)]
    public sealed class RestrictionChannel : ScriptableObject
    {
    }
}
