using UnityEngine;

// Опасная зона (Фаза 5). В отличие от DecayPatch (бьёт только врагов от каста игрока),
// Hazard бьёт по ПРОТИВОПОЛОЖНОЙ команде владельца — Зонёр сеет её под игрока, а статичные
// опасности арены тоже могут жалить того, кто туда зашёл. life<=0 → вечная зона.
public class Hazard : MonoBehaviour
{
    float radius;
    float dps;
    float life;
    bool eternal;
    Team ownerTeam;
    float tick;

    public static Hazard Spawn(Vector3 pos, float radius, float dps, float life, Color col, Team ownerTeam)
    {
        pos.y = 0.04f;
        var root = new GameObject("Опасная зона");
        root.transform.position = pos;

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Визуал";
        Object.Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(root.transform, false);
        disc.transform.localScale = new Vector3(radius * 2f, 0.03f, radius * 2f);
        Surfaces.Apply(disc.GetComponent<Renderer>(), Surfaces.Decay, col);

        var z = root.AddComponent<Hazard>();
        z.radius = radius;
        z.dps = dps;
        z.life = life;
        z.eternal = life <= 0f;
        z.ownerTeam = ownerTeam;
        return z;
    }

    void Update()
    {
        if (!eternal)
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
        }

        tick += Time.deltaTime;
        if (tick >= 0.5f)
        {
            tick = 0f;
            foreach (var c in Physics.OverlapSphere(transform.position, radius))
            {
                var h = c.GetComponentInParent<Health>();
                if (h != null && h.team != ownerTeam && !h.IsDead) h.TakeDamage(dps * 0.5f);
            }
        }
    }
}
