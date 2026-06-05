using System.Collections.Generic;
using UnityEngine;

// Полезная нагрузка каста: что форма делает с целью. Может нести несколько эффектов сразу
// (стек), плюс параметры Цепи (прыжки) и Привязки (DoT).
public struct SpellPayload
{
    public float damage;
    public float heal;          // для формы «На себя» + Лечить
    public bool freeze;
    public float slowFactor;
    public float slowDuration;
    public float knockback;
    public bool reveal;         // Раскрыть: метит цель
    public bool dispel;         // Диспел: снимает статусы/чары
    public bool transmute;      // Преобразовать: обрабатывается формой/средой (не тут)
    public float dot;           // Привязка: урон/сек
    public float dotDuration;
    public int chain;           // Цепь: число прыжков
    public float chainRange;
    public Vector3 PrevPos;     // точка вылета — для направления отбрасывания

    public void ApplyStatus(GameObject target)
    {
        if (freeze)
        {
            var s = target.GetComponentInParent<StatusReceiver>();
            if (s != null) s.ApplySlow(slowFactor, slowDuration);
        }
        if (knockback > 0f)
        {
            var e = target.GetComponentInParent<Enemy>();
            if (e != null) e.Knockback((target.transform.position - PrevPos).normalized, knockback);
        }
        if (reveal) Marker.Mark(target, 5f);
        if (dispel)
        {
            var s = target.GetComponentInParent<StatusReceiver>();
            if (s != null) s.Cleanse();
            var en = target.GetComponentInParent<Enchantment>();
            if (en != null) en.Strip();
        }
        if (dot > 0f)
        {
            var h = target.GetComponentInParent<Health>();
            if (h != null) BoundEffect.Attach(h, dot, dotDuration);
        }
    }
}

// Снаряд-Форма: летит по прямой, бьёт вражеские цели. Поддерживает коллбэк при попадании
// (под-форма по логике «ПРИ попадании») и прыжки «Цепи». Строится целиком в коде.
public class Projectile : MonoBehaviour
{
    Vector3 velocity;
    float life;
    float speed;
    SpellPayload payload;
    Team ownerTeam;
    System.Action<Vector3> onHit;
    int chain;
    float chainRange;
    Color color = Color.white;
    readonly HashSet<Health> hitSet = new HashSet<Health>();

    public static Projectile Spawn(Vector3 pos, Vector3 dir, float speed, float lifetime,
                                   SpellPayload payload, Team ownerTeam, Color color,
                                   System.Action<Vector3> onHit = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Снаряд";
        go.transform.position = pos;
        go.transform.localScale = Vector3.one * 0.4f;

        var col = go.GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.7f;

        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        go.GetComponent<Renderer>().material.color = color;

        var p = go.AddComponent<Projectile>();
        p.color = color;
        payload.PrevPos = pos;
        p.velocity = dir.normalized * speed;
        p.speed = speed;
        p.life = lifetime;
        p.payload = payload;
        p.ownerTeam = ownerTeam;
        p.onHit = onHit;
        p.chain = payload.chain;
        p.chainRange = payload.chainRange > 0f ? payload.chainRange : 5f;
        return p;
    }

    void Update()
    {
        payload.PrevPos = transform.position;
        transform.position += velocity * Time.deltaTime;
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        var h = other.GetComponentInParent<Health>();
        if (h == null || h.team == ownerTeam || h.IsDead || hitSet.Contains(h)) return;

        h.TakeDamage(payload.damage);
        payload.ApplyStatus(h.gameObject);
        hitSet.Add(h);
        Vfx.Burst(transform.position, color, 12, 4f, 0.16f, 0.4f); // брызги удара
        onHit?.Invoke(transform.position); // под-форма «ПРИ попадании»

        if (chain > 0)
        {
            var next = NearestOther();
            if (next != null)
            {
                chain--;
                Vector3 d = next.transform.position - transform.position; d.y = 0f;
                if (d.sqrMagnitude > 0.0001f) velocity = d.normalized * speed;
                return; // прыгаем дальше, не уничтожаемся
            }
        }
        Destroy(gameObject);
    }

    Health NearestOther()
    {
        Health best = null;
        float bestSqr = chainRange * chainRange;
        foreach (var hh in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (hh == null || hh.IsDead || hh.team == ownerTeam || hitSet.Contains(hh)) continue;
            float sqr = (hh.transform.position - transform.position).sqrMagnitude;
            if (sqr <= bestSqr) { bestSqr = sqr; best = hh; }
        }
        return best;
    }
}
