using UnityEngine;

// Руна-ловушка (form_rune): лежит на земле, при входе врага детонирует AoE-применением
// нагрузки. С узлом «СПУСТЯ t» взводится с задержкой. Строится целиком в коде.
public class Rune : MonoBehaviour
{
    SpellPayload payload;
    Team ownerTeam;
    float radius;
    float lifetime = 30f;
    float armTimer;
    bool armed;

    public static Rune Spawn(Vector3 pos, float radius, SpellPayload payload, float armDelay, Team ownerTeam, Color col)
    {
        pos.y = 0.05f;
        var root = new GameObject("Руна");
        root.transform.position = pos;

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Визуал";
        Object.Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(root.transform, false);
        disc.transform.localScale = new Vector3(radius * 1.1f, 0.04f, radius * 1.1f);
        disc.GetComponent<Renderer>().material.color = new Color(col.r, col.g, col.b, 1f);

        var trig = root.AddComponent<SphereCollider>();
        trig.isTrigger = true;
        trig.radius = radius;
        trig.center = new Vector3(0f, 1f, 0f);

        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        var r = root.AddComponent<Rune>();
        r.payload = payload;
        r.ownerTeam = ownerTeam;
        r.radius = radius;
        r.armTimer = armDelay;
        r.armed = armDelay <= 0f;
        return r;
    }

    void Update()
    {
        if (!armed)
        {
            armTimer -= Time.deltaTime;
            if (armTimer <= 0f) armed = true;
        }
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!armed) return;
        var h = other.GetComponentInParent<Health>();
        if (h != null && h.team != ownerTeam && !h.IsDead) Detonate();
    }

    void Detonate()
    {
        payload.PrevPos = transform.position;
        foreach (var c in Physics.OverlapSphere(transform.position, radius))
        {
            var h = c.GetComponentInParent<Health>();
            if (h != null && h.team != ownerTeam && !h.IsDead)
            {
                h.TakeDamage(payload.damage);
                payload.ApplyStatus(h.gameObject);
            }
        }
        Destroy(gameObject);
    }
}
