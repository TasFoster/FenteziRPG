using System;
using System.Collections.Generic;

// Сохраняемое определение скрипта — ссылается на узлы по id (а не по объекту),
// поэтому переживает сериализацию в JSON и пересборку лоадаута (04_План §4.3).
[Serializable]
public class ScriptDefinition
{
    public string name = "Скрипт";
    public int slot = 0;
    public List<string> nodeIds = new List<string>();

    // Дефолтный сток (доли, сумма = 1). В бою его можно перенаправить (Shift).
    public float sinkSelf = 0f;
    public float sinkEnvironment = 1f;
    public float sinkDebt = 0f;
    public float sinkReservoir = 0f;

    public int chainJumps = 0;

    public SinkAllocation Sink => new SinkAllocation
    {
        self = sinkSelf,
        environment = sinkEnvironment,
        debt = sinkDebt,
        reservoir = sinkReservoir
    };

    public bool IsEmpty => nodeIds == null || nodeIds.Count == 0;

    // Собирает рантайм-модель, подтягивая ноды из каталога по id.
    public ScriptModel ToModel(NodeCatalogSO catalog)
    {
        var m = new ScriptModel { name = name, slot = slot, sink = Sink, chainJumps = chainJumps };
        if (catalog != null && nodeIds != null)
            foreach (var id in nodeIds)
            {
                var n = catalog.Get(id);
                if (n != null) m.nodes.Add(n);
            }
        return m;
    }
}

// Весь лоадаут игрока: базовый каст (ЛКМ) + слоты 1..N. Сохраняется одним JSON-файлом.
[Serializable]
public class LoadoutData
{
    public ScriptDefinition baseCast;
    public List<ScriptDefinition> slots = new List<ScriptDefinition>();

    public static LoadoutData CreateDefault()
    {
        var d = new LoadoutData
        {
            // Базовый каст (ЛКМ): дешёвый кинетический снаряд, сток в окружение.
            baseCast = new ScriptDefinition
            {
                name = "Базовый каст",
                slot = -1,
                nodeIds = new List<string> { "src_kinetic", "form_projectile", "eff_accelerate" },
                sinkSelf = 0f,
                sinkEnvironment = 1f
            }
        };
        // Слот 1: Морозный шип (Термо+Снаряд+Заморозить), сток в окружение.
        d.slots.Add(new ScriptDefinition
        {
            name = "Морозный шип",
            slot = 0,
            nodeIds = new List<string> { "src_thermo", "form_projectile", "eff_freeze" },
            sinkEnvironment = 1f
        });
        // Пустые слоты 2..4 — наполняются в верстаке (Фаза 4).
        for (int i = 1; i < 4; i++)
            d.slots.Add(new ScriptDefinition { name = $"Слот {i + 1}", slot = i, nodeIds = new List<string>() });
        return d;
    }
}
