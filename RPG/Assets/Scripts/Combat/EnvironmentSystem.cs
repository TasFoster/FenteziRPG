using System.Collections.Generic;
using UnityEngine;

// Сердце оси «среда» (04_План §4.2): сток в окружение порождает персистентные эффекты
// поверхностей, природные резервуары удешевляют каст, долг копит Искажение.
public class EnvironmentSystem : MonoBehaviour
{
    [Header("Лёд (Термо в окружение)")]
    public float iceLifetime = 9f;
    public float iceRadiusPerEnergy = 0.22f;
    public float iceMinRadius = 1.5f;
    public float iceMaxRadius = 4.5f;

    [Header("Искажение (долг)")]
    public float totalDistortion;

    List<Reservoir> reservoirs;

    // Сток в окружение: эффект поверхности по природе Источника.
    public void SpawnSinkEffect(NodeSO source, Vector3 pos, float energy)
    {
        if (energy <= 0f) return;
        pos.y = 0.02f;
        string id = source != null ? source.id : "";
        float r = Mathf.Clamp(energy * iceRadiusPerEnergy, iceMinRadius, iceMaxRadius);
        switch (id)
        {
            case "src_thermo": // лёд (скольжение)
                IceField.Spawn(pos, r, iceLifetime);
                break;
            case "src_entropy": // гниль-распад (урон по площади)
                DecayPatch.Spawn(pos, r, energy * 0.25f, iceLifetime, new Color(0.5f, 0.35f, 0.6f));
                break;
            case "src_bio": // споры/гниль
                DecayPatch.Spawn(pos, r, energy * 0.2f, iceLifetime, new Color(0.4f, 0.7f, 0.35f));
                break;
            case "src_kinetic": // обрушение → толчок всех рядом наружу
                foreach (var c in Physics.OverlapSphere(pos, r))
                {
                    var en = c.GetComponentInParent<Enemy>();
                    if (en != null) en.Knockback(en.transform.position - pos, energy * 0.4f);
                }
                break;
            default: // прочие домены — нейтральный след-распад
                DecayPatch.Spawn(pos, r, energy * 0.15f, iceLifetime * 0.6f, new Color(0.6f, 0.6f, 0.6f));
                break;
        }
    }

    // Преобразовать материю (эффект eff_transmute): обращает точку в зону распада.
    public void Transmute(Vector3 pos)
    {
        pos.y = 0.03f;
        DecayPatch.Spawn(pos, 2.5f, 4f, 8f, new Color(0.55f, 0.45f, 0.25f));
    }

    // Сток в долг: копим Искажение в зоне (глитч-твари/деградация — Фаза 5+).
    public void AddDistortion(Vector3 pos, float energy)
    {
        totalDistortion += Mathf.Max(0f, energy);
    }

    // Скидка от природного резервуара рядом (доля Цены [0..1], которую он покрывает).
    public float ReservoirDiscount(NodeSO source, Vector3 pos)
    {
        if (source == null) return 0f;
        if (reservoirs == null)
            reservoirs = new List<Reservoir>(FindObjectsByType<Reservoir>(FindObjectsSortMode.None));

        float best = 0f;
        foreach (var rv in reservoirs)
        {
            if (rv == null || rv.Blocked) continue;   // заглушенный Якорем — не даёт скидки
            if (rv.domainSourceId == source.id &&
                Vector3.Distance(pos, rv.transform.position) <= rv.radius)
                best = Mathf.Max(best, rv.discount);
        }
        return best;
    }
}
