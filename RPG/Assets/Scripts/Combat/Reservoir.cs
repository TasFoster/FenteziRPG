using UnityEngine;

// Природный резервуар домена (костёр = Термо, поток = Кинетика). Если игрок в радиусе,
// часть Цены подходящего каста берётся отсюда — почти бесплатно по Н (03 §2.2).
public class Reservoir : MonoBehaviour
{
    public string domainSourceId = "src_thermo";
    public float radius = 4f;
    [Range(0f, 1f)] public float discount = 0.8f;

    // Якорь, сидящий на резервуаре, глушит скидку, пока жив (Фаза 5).
    public bool Blocked;

    // Текстура домена на визуале резервуара (Фаза 6): Костёр-Термо → лава/огонь.
    void Awake()
    {
        var r = GetComponentInChildren<Renderer>();
        if (r == null) return;
        if (domainSourceId == "src_thermo") Surfaces.Apply(r, Surfaces.Lava, new Color(1f, 0.6f, 0.25f));
        else if (domainSourceId == "src_kinetic") Surfaces.Apply(r, Surfaces.Ice, new Color(0.5f, 0.75f, 1f));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
