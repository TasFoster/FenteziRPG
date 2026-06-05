using System.Collections.Generic;
using UnityEngine;

// Персистентная наледь: лежит ~lifetime секунд, сущности на ней скользят (Фаза 3).
// Строится целиком в коде: плоский цилиндр-визуал + триггер-объём на всю высоту.
public class IceField : MonoBehaviour
{
    float life;
    readonly HashSet<SurfaceAgent> inside = new HashSet<SurfaceAgent>();
    Renderer visual;
    Color baseColor;

    public static IceField Spawn(Vector3 pos, float radius, float lifetime)
    {
        var root = new GameObject("Лёд");
        root.transform.position = pos;

        var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        disc.name = "Визуал";
        Object.Destroy(disc.GetComponent<Collider>());
        disc.transform.SetParent(root.transform, false);
        disc.transform.localScale = new Vector3(radius * 2f, 0.03f, radius * 2f);
        var r = disc.GetComponent<Renderer>();
        Surfaces.Apply(r, Surfaces.Ice, new Color(0.6f, 0.85f, 1f));

        var box = root.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(radius * 2f, 3f, radius * 2f);
        box.center = new Vector3(0f, 1.5f, 0f);

        var ice = root.AddComponent<IceField>();
        ice.life = lifetime;
        ice.visual = r;
        ice.baseColor = r.material.color;
        return ice;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (visual != null && life < 2f)
        {
            float a = Mathf.Clamp01(life / 2f);
            visual.material.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
        }
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other)
    {
        var a = other.GetComponentInParent<SurfaceAgent>();
        if (a != null && inside.Add(a)) a.EnterIce();
    }

    void OnTriggerExit(Collider other)
    {
        var a = other.GetComponentInParent<SurfaceAgent>();
        if (a != null && inside.Remove(a)) a.ExitIce();
    }

    void OnDestroy()
    {
        foreach (var a in inside) if (a != null) a.ExitIce();
        inside.Clear();
    }
}
