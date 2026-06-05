using UnityEngine;

// Дрон/Турель (form_drone): автономный объект, периодически бьёт ближайшего врага
// эффектом скрипта (как под-скрипт). Живёт lifetime, затем исчезает. Строится в коде.
public class Drone : MonoBehaviour
{
    SpellPayload payload;
    Team ownerTeam;
    float projSpeed;
    Color color;
    float fireInterval = 1.2f;
    float range = 14f;
    float life = 12f;
    float timer;

    public static Drone Spawn(Vector3 pos, SpellPayload payload, Team ownerTeam, Color col, float projSpeed)
    {
        pos.y = 0f;
        var root = new GameObject("Дрон");
        root.transform.position = pos;

        var baseGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        baseGo.name = "Опора";
        Object.Destroy(baseGo.GetComponent<Collider>());
        baseGo.transform.SetParent(root.transform, false);
        baseGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        baseGo.transform.localScale = new Vector3(0.4f, 0.5f, 0.4f);
        baseGo.GetComponent<Renderer>().material.color = new Color(0.3f, 0.3f, 0.35f);

        var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
        head.name = "Излучатель";
        Object.Destroy(head.GetComponent<Collider>());
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0f, 1.1f, 0f);
        head.transform.localScale = Vector3.one * 0.5f;
        head.GetComponent<Renderer>().material.color = col;

        var d = root.AddComponent<Drone>();
        d.payload = payload;
        d.ownerTeam = ownerTeam;
        d.color = col;
        d.projSpeed = projSpeed;
        return d;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        var target = NearestEnemy();
        if (target == null) return;
        timer = fireInterval;

        Vector3 origin = transform.position + Vector3.up * 1.1f;
        Vector3 dir = target.transform.position - origin; dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        Projectile.Spawn(origin + dir * 0.6f, dir, projSpeed, 3f, payload, ownerTeam, color);
    }

    Health NearestEnemy()
    {
        Health best = null;
        float bestSqr = range * range;
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || h.IsDead || h.team == ownerTeam) continue;
            float sqr = (h.transform.position - transform.position).sqrMagnitude;
            if (sqr <= bestSqr) { bestSqr = sqr; best = h; }
        }
        return best;
    }
}
