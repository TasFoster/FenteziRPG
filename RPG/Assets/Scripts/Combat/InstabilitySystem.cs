using System;
using UnityEngine;

// Нестабильность — ритм боя (03 §2.3). Растёт за каст, спадает в простое.
// Пороги: Резонанс(50)/Перегрев(80)/Срыв(100). На Срыве — сброс и оглушение.
public class InstabilitySystem : MonoBehaviour
{
    public float value;
    public float decayPerSecond = 8f;
    public float max = 100f;

    [Header("Срыв")]
    public float breakdownStun = 1.2f;
    float stunTimer;

    public event Action OnBreakdown;

    public enum Tier { Stable, Resonance, Overheat }

    public Tier CurrentTier =>
        value >= 80f ? Tier.Overheat :
        value >= 50f ? Tier.Resonance : Tier.Stable;

    // Множитель Цены от тира (§2.3): Резонанс +25%, Перегрев +50%.
    public float CostMultiplier =>
        CurrentTier == Tier.Overheat ? 1.5f :
        CurrentTier == Tier.Resonance ? 1.25f : 1f;

    public bool IsStunned => stunTimer > 0f;

    public string TierLabel =>
        CurrentTier == Tier.Overheat ? "Перегрев" :
        CurrentTier == Tier.Resonance ? "Резонанс" : "Стабильно";

    void Update()
    {
        if (stunTimer > 0f) { stunTimer -= Time.deltaTime; return; }
        if (value > 0f) value = Mathf.Max(0f, value - decayPerSecond * Time.deltaTime);
    }

    public void Add(float n)
    {
        if (IsStunned) return;
        value += Mathf.Max(0f, n);
        if (value >= max) Breakdown();
    }

    void Breakdown()
    {
        value = 0f;
        stunTimer = breakdownStun;
        Debug.Log("[ИСТОК] СРЫВ! Принудительный сброс Нестабильности и оглушение мага.");
        OnBreakdown?.Invoke();
    }
}
