using System.Collections.Generic;
using UnityEngine;

// Куда ложится Цена каста — закон сохранения (§2.2). Сумма долей = 1 (100% Э).
// Долг и резервуар «бесплатны» по Нестабильности (§8): Н даёт только self+environment.
[System.Serializable]
public struct SinkAllocation
{
    [Range(0f, 1f)] public float self;        // на себя (Отдача): самоурон/уязвимость
    [Range(0f, 1f)] public float environment; // в окружение (Побочка): лёд/обрушение/гниль
    [Range(0f, 1f)] public float debt;        // в долг: бесплатно сейчас, копит Искажение
    [Range(0f, 1f)] public float reservoir;   // из природного резервуара арены (костёр/поток)

    // Часть Цены, дающая Нестабильность (всё, что не долг и не резервуар).
    public float NonFreeFraction => Mathf.Clamp01(self + environment);
    public float Total => self + environment + debt + reservoir;

    public static SinkAllocation ToEnvironment => new SinkAllocation { environment = 1f };
    public static SinkAllocation ToSelf => new SinkAllocation { self = 1f };
    public static SinkAllocation ToDebt => new SinkAllocation { debt = 1f };
}

// Собранный скрипт-заклинание: цепочка узлов + распределение стока + слот.
// «Движок крафта» — считается полностью без графики (см. 04_План §4.1).
[System.Serializable]
public class ScriptModel
{
    public string name = "Безымянный скрипт";
    public int slot = 0;
    public List<NodeSO> nodes = new List<NodeSO>();
    public SinkAllocation sink = SinkAllocation.ToEnvironment;

    [Tooltip("Прыжки модификатора «Цепь»: +25% Цены за каждый прыжок (§7)")]
    public int chainJumps = 0;

    // --- Сложность (§8): Σ С всех узлов. Условие валидности С ≤ ПС. ---
    public int TotalComplexity()
    {
        int sum = 0;
        foreach (var n in nodes) if (n != null) sum += n.complexity;
        return sum;
    }

    public bool HasCategory(NodeCategory c)
    {
        foreach (var n in nodes) if (n != null && n.category == c) return true;
        return false;
    }

    // Валидность по правилам сборки (грамматика глифов) — см. ScriptRules / 03 §12.
    public bool IsValid(int throughput)
    {
        return ScriptRules.Check(this, throughput).Valid;
    }

    // --- Цена Э (§8): База_Э(Эффекты) × множители модификаторов (Усилить/Эхо/Цепь). ---
    public float ComputeCost()
    {
        float baseE = 0f;
        foreach (var n in nodes)
            if (n != null && n.category == NodeCategory.Effect) baseE += n.baseEnergy;

        float mul = 1f;
        foreach (var n in nodes)
        {
            if (n == null || n.category != NodeCategory.Modifier) continue;
            mul *= (n.costMul > 0f ? n.costMul : 1f);
            if (n.id == "mod_chain" && chainJumps > 0) mul *= 1f + 0.25f * chainJumps;
        }
        return baseE * mul;
    }

    // --- Нестабильность Н (§8): округл(Э_небесплатной / 4) × модификаторы темпа. ---
    // Компрессия ×1.5, Стабилизатор ×0.5 (через instabilityMul узлов).
    public int ComputeInstability()
    {
        float nonFree = ComputeCost() * sink.NonFreeFraction;

        float tempoMul = 1f;
        foreach (var n in nodes)
        {
            if (n == null || n.category != NodeCategory.Modifier) continue;
            tempoMul *= (n.instabilityMul > 0f ? n.instabilityMul : 1f);
        }
        return Mathf.RoundToInt(nonFree / 4f * tempoMul);
    }
}
