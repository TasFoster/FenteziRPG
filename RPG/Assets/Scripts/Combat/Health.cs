using System;
using UnityEngine;

public enum Team { Player, Enemy }

// Здоровье. Манекен может авто-возрождаться, чтобы цикл проверки боя не прерывался.
public class Health : MonoBehaviour
{
    public Team team = Team.Enemy;
    public float maxHP = 20f;
    public float currentHP;
    public bool respawn = false;
    public float respawnDelay = 3f;

    public event Action<Health> OnDeath;
    public event Action<Health, float> OnDamaged;

    Vector3 startPos;
    bool dead;

    public bool IsDead => dead;
    public float Fraction => maxHP > 0f ? Mathf.Clamp01(currentHP / maxHP) : 0f;

    void Awake()
    {
        currentHP = maxHP;
        startPos = transform.position;
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f) return;
        var ench = GetComponent<Enchantment>();       // чары режут урон, пока не сняты Диспелом
        if (ench != null) amount *= ench.DamageMul;
        if (amount <= 0f) return;
        currentHP -= amount;
        OnDamaged?.Invoke(this, amount);
        Vfx.Burst(transform.position + Vector3.up, new Color(1f, 0.5f, 0.4f), 8, 3f, 0.13f, 0.35f);
        if (currentHP <= 0f) Die();
    }

    public void Heal(float amount)
    {
        if (dead || amount <= 0f) return;
        currentHP = Mathf.Min(maxHP, currentHP + amount);
    }

    void Die()
    {
        dead = true;
        currentHP = 0f;
        // Облако распада на смерть — читаемая «гибель скрипта/твари».
        Color puff = team == Team.Player ? new Color(0.9f, 0.3f, 0.3f) : new Color(0.8f, 0.85f, 1f);
        Vfx.Burst(transform.position + Vector3.up, puff, 26, 5f, 0.22f, 0.7f);
        OnDeath?.Invoke(this);
        SetVisible(false);
        if (respawn) Invoke(nameof(Respawn), respawnDelay);
    }

    void Respawn()
    {
        dead = false;
        currentHP = maxHP;
        transform.position = startPos;
        SetVisible(true);
    }

    // Манекен не выключаем целиком (иначе Invoke не сработает) — гасим рендер и коллайдер.
    void SetVisible(bool on)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on;
    }
}
