using UnityEngine;

// Купол/Щит (form_shield): защитная зона. Отталкивает врагов наружу и применяет статус
// эффекта вошедшим. Как первичная форма — следует за кастером; как под-форма (по триггеру)
// — статичный купол в точке события (где попал снаряд и т.п.).
public class Shield : MonoBehaviour
{
    SpellPayload payload;
    Team ownerTeam;
    float radius;
    float life;
    const float Repel = 1.4f;

    // Первичный купол — следует за владельцем.
    public static Shield Spawn(Transform owner, float radius, float duration, SpellPayload payload, Team ownerTeam, Color col)
    {
        var root = new GameObject("Щит-купол");
        root.transform.SetParent(owner, false);
        root.transform.localPosition = Vector3.zero; // центр на владельце (y≈1)
        return Build(root, radius, duration, payload, ownerTeam, col);
    }

    // Под-форма — статичный купол в мировой точке (центр ~y1, диск на полу).
    public static Shield SpawnAt(Vector3 pos, float radius, float duration, SpellPayload payload, Team ownerTeam, Color col)
    {
        var root = new GameObject("Щит-купол");
        root.transform.position = new Vector3(pos.x, 1f, pos.z);
        return Build(root, radius, duration, payload, ownerTeam, col);
    }

    static Shield Build(GameObject root, float radius, float duration, SpellPayload payload, Team ownerTeam, Color col)
    {
        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Визуал";
        Object.Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(root.transform, false);
        disc.transform.localPosition = new Vector3(0f, -0.97f, 0f); // на пол
        disc.transform.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
        disc.GetComponent<Renderer>().material.color = new Color(col.r, col.g, col.b, 1f);

        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.radius = radius;

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var s = root.AddComponent<Shield>();
        s.payload = payload;
        s.ownerTeam = ownerTeam;
        s.radius = radius;
        s.life = duration;
        return s;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        var h = other.GetComponentInParent<Health>();
        if (h != null && h.team != ownerTeam && !h.IsDead) payload.ApplyStatus(h.gameObject);
    }

    void OnTriggerStay(Collider other)
    {
        var en = other.GetComponentInParent<Enemy>();
        var h = other.GetComponentInParent<Health>();
        if (en != null && h != null && h.team != ownerTeam && !h.IsDead)
        {
            Vector3 outDir = en.transform.position - transform.position; outDir.y = 0f;
            en.Knockback(outDir, Repel);
        }
    }
}
