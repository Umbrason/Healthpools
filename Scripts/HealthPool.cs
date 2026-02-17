using System;
using System.Collections.Generic;
using UnityEngine;

public class HealthPool : MonoBehaviour
{
    [field: SerializeField] private int m_Size;
    public int Size
    {
        get => m_Size; set
        {
            if (m_Size == value) return;
            Current = Mathf.Clamp(Current + Mathf.Max(0, value - m_Size), 0, value);
            m_Size = value;
            OnSizeChanged?.Invoke();
            OnModified?.Invoke();
            if (value == 0) OnDepleted?.Invoke();
        }
    }

    [field: SerializeField]
    private int m_Current;
    public int Current
    {
        get => m_Current; set
        {
            value = Mathf.Clamp(value, 0, Size);
            if (m_Current == value) return;
            var prev = m_Current;
            m_Current = value;
            OnModified?.Invoke();
            if (prev > m_Current) OnDamaged?.Invoke(new(this, m_Current - prev, m_Current <= 0 && prev > 0, null, Vector3.zero));
            else OnHealed?.Invoke(new(this, m_Current - prev, m_Current <= 0 && prev > 0, null, Vector3.zero));
            if (m_Current <= 0) OnDepleted?.Invoke();
        }
    }
    public float Normalized => Current / (float)Size;
    public event Action OnModified;
    public event Action OnDepleted;
    public event Action OnSizeChanged;

    public event Action<HealthEvent.HitReport> OnDamaged;
    public event Action<HealthEvent.HitReport> OnHealed;

    void Awake()
    {
        this.OnModified += MirrorOnModified;
        this.OnSizeChanged += MirrorOnSizeChanged;
    }

    void FixedUpdate()
    {
        ProcessHealthEvents();
    }

    private readonly Dictionary<Guid, (HealthEvent healthEvent, int multiplier)> unprocessedDamageEvents = new();
    private readonly HashSet<Guid> processedDamageEvents = new();
    public void RegisterHealthEvent(HealthEvent healthEvent, int multiplier = 1)
    {
        if (processedDamageEvents.Contains(healthEvent.GUID)) return;
        var existingMultiplier = unprocessedDamageEvents.ContainsKey(healthEvent.GUID) ? unprocessedDamageEvents[healthEvent.GUID].multiplier : 0;
        unprocessedDamageEvents[healthEvent.GUID] = (healthEvent, Mathf.Max(existingMultiplier, multiplier));
    }

    public void IgnoreHealthEvent(HealthEvent healthEvent)
    {
        processedDamageEvents.Add(healthEvent.GUID);
        healthEvent.OnReleased += () => processedDamageEvents.Remove(healthEvent.GUID);
    }

    private void ProcessHealthEvents()
    {
        int prev = m_Current;
        foreach ((var healthEvent, var multiplier) in unprocessedDamageEvents.Values)
        {
            processedDamageEvents.Add(healthEvent.GUID);
            healthEvent.OnReleased += () => processedDamageEvents.Remove(healthEvent.GUID);
            this.m_Current += healthEvent.Amount * multiplier;
        }
        m_Current = Mathf.Clamp(m_Current, 0, Size);
        foreach ((var healthEvent, var multiplier) in unprocessedDamageEvents.Values)
        {
            var hitReport = healthEvent.ReportHit(this, healthEvent.Amount * multiplier, this.m_Current == 0);
            if (healthEvent.Amount < 0) OnDamaged?.Invoke(hitReport);
            else if (healthEvent.Amount > 0) OnHealed?.Invoke(hitReport);
        }
        unprocessedDamageEvents.Clear();
        if (prev == m_Current) return;
        OnModified?.Invoke();
        if (m_Current == 0) OnDepleted?.Invoke();
    }


    public void MirrorOnModified()
    {
        foreach (var healthPool in MirroringHealthpools)
            healthPool.Current = this.Current;
    }
    public void MirrorOnSizeChanged()
    {
        foreach (var healthPool in MirroringHealthpools)
            healthPool.Size = this.Size;
    }
    private readonly HashSet<HealthPool> MirroringHealthpools = new();
    public void RegisterMirroringHealthpool(HealthPool other) => MirroringHealthpools.Add(other);
    public void UnregisterMirroringHealthpool(HealthPool other) => MirroringHealthpools.Remove(other);
    
    public void SetSizeNoNotify(int size) => this.m_Size = size;
    public void SetCurrentNoNotify(int current) => this.m_Current = current;
}