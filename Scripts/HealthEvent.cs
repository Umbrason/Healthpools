using System;
using UnityEngine;

public class HealthEvent
{
    public Guid GUID { get; }
    public int Amount { get; }
    public bool CanCrit { get; }
    public GameObject Source { get; }
    public Func<HealthPool, Vector3> KnockbackFunc { get; }

    public event Action OnReleased;
    public void Release() => OnReleased?.Invoke();

    public event Action<HitReport> OnHitHealthPool;
    public HitReport ReportHit(HealthPool pool, int changeAmount, bool depleted)
    {
        var report = new HitReport(pool, changeAmount, depleted, Source, KnockbackFunc?.Invoke(pool) ?? (pool.transform.position - Source.transform.position).normalized);
        OnHitHealthPool?.Invoke(report);
        return report;
    }

    public readonly struct HitReport
    {
        public readonly HealthPool pool;
        public readonly int changeAmount;
        public readonly bool depleted;
        public readonly GameObject source;
        public readonly Vector3 knockbackDirection;

        public HitReport(HealthPool pool, int changeAmount, bool depleted, GameObject source, Vector3 knockbackDirection)
        {
            this.pool = pool;
            this.changeAmount = changeAmount;
            this.depleted = depleted;
            this.source = source;
            this.knockbackDirection = knockbackDirection;
        }
    }

    private HealthEvent(int amount, bool canCrit = true, GameObject source = null, Func<HealthPool, Vector3> knockbackFunc = null)
    {
        this.GUID = Guid.NewGuid();
        this.Amount = amount;
        this.CanCrit = canCrit;
        this.Source = source;
        this.KnockbackFunc = knockbackFunc;
    }
    public static HealthEvent Damage(uint amount, bool canCrit = true, GameObject source = null, Func<HealthPool, Vector3> knockbackFunc = null) => new(-(int)amount, canCrit, source, knockbackFunc);
    public static HealthEvent Heal(uint amount, bool canCrit = true, GameObject source = null, Func<HealthPool, Vector3> knockbackFunc = null) => new((int)amount, canCrit, source, knockbackFunc);
}