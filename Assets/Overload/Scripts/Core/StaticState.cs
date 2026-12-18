using UnityEngine;

namespace Overload
{
    /// <summary>
    /// Clears cached statics at the start of every play session.
    /// The project runs with "Enter Play Mode Options" enabled and Domain Reload disabled for fast
    /// iteration, which means static fields survive between Play sessions while the ScriptableObjects,
    /// sprites and objects created at runtime are destroyed. Without this reset the second Play would
    /// keep dead references: no pickup drops, a missing Core Warden and stale UI sprites.
    /// </summary>
    public static class StaticState
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll()
        {
            GameContent.ResetCache();
            PickupContent.ResetCache();
            EnemyBase.ResetStatics();
            UiSprites.ResetCache();
            UiFonts.ResetCache();
        }
    }
}
