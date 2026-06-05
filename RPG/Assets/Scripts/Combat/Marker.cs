using UnityEngine;

// Метка раскрытия (эффект «Раскрыть»): жёлтый маркер над целью на время.
public class Marker : MonoBehaviour
{
    float life;

    public static void Mark(GameObject target, float duration)
    {
        var existing = target.GetComponentInChildren<Marker>();
        if (existing != null) { existing.life = Mathf.Max(existing.life, duration); return; }

        var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        m.name = "Метка";
        Object.Destroy(m.GetComponent<Collider>());
        m.transform.SetParent(target.transform, false);
        m.transform.localPosition = new Vector3(0f, 1.7f, 0f);
        m.transform.localScale = Vector3.one * 0.3f;
        m.GetComponent<Renderer>().material.color = new Color(1f, 0.9f, 0.2f);
        m.AddComponent<Marker>().life = duration;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}
