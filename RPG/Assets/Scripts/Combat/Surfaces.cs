using UnityEngine;

// Реестр текстурных материалов поверхностей (Фаза 6). Материалы лежат в
// Resources/Surfaces/* и грузятся лениво. Если материала нет (текстуры ещё не созданы) —
// Apply молча оставляет прежний цветной вид, поэтому код безопасен и до появления ассетов.
public static class Surfaces
{
    static Material ground, ice, lava, decay;
    static bool loaded;

    static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        ground = Resources.Load<Material>("Surfaces/Ground");
        ice    = Resources.Load<Material>("Surfaces/Ice");
        lava   = Resources.Load<Material>("Surfaces/Lava");
        decay  = Resources.Load<Material>("Surfaces/Decay");
    }

    public static Material Ground { get { EnsureLoaded(); return ground; } }
    public static Material Ice    { get { EnsureLoaded(); return ice; } }
    public static Material Lava   { get { EnsureLoaded(); return lava; } }
    public static Material Decay  { get { EnsureLoaded(); return decay; } }

    // Назначить рендереру текстурный материал (с тинтом поверх базовой карты для цвет-кода).
    // Нет материала — откатываемся на простой цвет, как было.
    public static void Apply(Renderer r, Material shared, Color tint)
    {
        if (r == null) return;
        if (shared != null)
        {
            var m = new Material(shared);
            m.color = tint;             // _BaseColor умножается на _BaseMap — сохраняем цвет-код
            r.material = m;
        }
        else
        {
            r.material.color = tint;
        }
    }
}
