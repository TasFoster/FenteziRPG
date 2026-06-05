using UnityEngine;

// Зона распада/гнили: периодически бьёт врагов внутри. Используется стоком Энтропии/Био
// в окружение и эффектом «Преобразовать материю». Строится в коде.
public class DecayPatch : MonoBehaviour
{
    float radius;
    float dps;
    float life;
    float tick;

    public static DecayPatch Spawn(Vector3 pos, float radius, float dps, float life, Color col)
    {
        pos.y = 0.03f;
        var root = new GameObject("Распад");
        root.transform.position = pos;

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Визуал";
        Object.Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(root.transform, false);
        disc.transform.localScale = new Vector3(radius * 2f, 0.03f, radius * 2f);
        Surfaces.Apply(disc.GetComponent<Renderer>(), Surfaces.Decay, col);

        var d = root.AddComponent<DecayPatch>();
        d.radius = radius;
        d.dps = dps;
        d.life = life;
        return d;
    }

    void Update()
    {
        life -= Time.deltaTime;
        tick += Time.deltaTime;
        if (tick >= 0.5f)
        {
            tick = 0f;
            foreach (var c in Physics.OverlapSphere(transform.position, radius))
            {
                var h = c.GetComponentInParent<Health>();
                if (h != null && h.team == Team.Enemy && !h.IsDead) h.TakeDamage(dps * 0.5f);
            }
        }
        if (life <= 0f) Destroy(gameObject);
    }
}
