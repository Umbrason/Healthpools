using UnityEngine;

public class Hitbox : MonoBehaviour
{
    [field: SerializeField] public bool IsCritical { get; private set; }
    Cached<HealthPool> cached_HealthPool = new(Cached<HealthPool>.GetOption.Parent);
    HealthPool HealthPool => cached_HealthPool[this];
    public void RegisterDamageEvent(HealthEvent damageEvent)
    {
        if (enabled)
            HealthPool.RegisterHealthEvent(damageEvent, (IsCritical && damageEvent.CanCrit ? 2 : 1) * (enabled ? 1 : 0));
    }
}