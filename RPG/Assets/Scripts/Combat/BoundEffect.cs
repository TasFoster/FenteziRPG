using UnityEngine;

// Привязка (form_bind): висит на цели и тикает уроном (DoT). Снимается смертью носителя.
public class BoundEffect : MonoBehaviour
{
    Health host;
    float dps;
    float life;
    float tick;

    public static void Attach(Health host, float dps, float duration)
    {
        if (host == null) return;
        var b = host.GetComponent<BoundEffect>();
        if (b == null) b = host.gameObject.AddComponent<BoundEffect>();
        b.host = host;
        b.dps = Mathf.Max(b.dps, dps);
        b.life = Mathf.Max(b.life, duration);
    }

    void Update()
    {
        if (host == null || host.IsDead) { Destroy(this); return; }
        life -= Time.deltaTime;
        tick += Time.deltaTime;
        if (tick >= 0.5f) { host.TakeDamage(dps * 0.5f); tick = 0f; }
        if (life <= 0f) Destroy(this);
    }
}
