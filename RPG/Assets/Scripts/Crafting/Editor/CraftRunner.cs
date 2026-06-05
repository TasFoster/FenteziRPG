#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// Отладочный ранер движка крафта: собирает скрипт из узлов каталога и печатает
// разбор (С / Э / Н / валидность) в консоль. Проверка движка без графики (04_План §4.1).
public static class CraftRunner
{
    const string Folder = "Assets/Catalog/Nodes";

    // Эталон 03_Механика_крафта.md §8.1: ожидаем С6 / Э5 / Н+1.
    [MenuItem("ИСТОК/Тест: разобрать «Морозный шип»")]
    public static void RunFrostSpike()
    {
        var thermo = Load("src_thermo");
        var projectile = Load("form_projectile");
        var freeze = Load("eff_freeze");
        if (thermo == null || projectile == null || freeze == null)
        {
            Debug.LogError("[ИСТОК] Узлы каталога не найдены. Сначала: меню ИСТОК → «Сгенерировать каталог нодов».");
            return;
        }

        var script = new ScriptModel { name = "Морозный шип", slot = 0, sink = SinkAllocation.ToEnvironment };
        script.nodes.Add(thermo);     // Термо(−)   С2
        script.nodes.Add(projectile); // Снаряд     С2
        script.nodes.Add(freeze);     // Заморозить С2, Э5

        Debug.Log(Report(script, 12));

        // Самопроверка эталонных чисел.
        bool ok = script.TotalComplexity() == 6
               && Mathf.Approximately(script.ComputeCost(), 5f)
               && script.ComputeInstability() == 1;
        if (ok) Debug.Log("[ИСТОК] ✓ Эталон §8.1 сошёлся: С6 / Э5 / Н+1.");
        else Debug.LogError("[ИСТОК] ✗ Эталон §8.1 НЕ сошёлся — проверь таблицы/формулы.");
    }

    static NodeSO Load(string id) => AssetDatabase.LoadAssetAtPath<NodeSO>($"{Folder}/{id}.asset");

    public static string Report(ScriptModel s, int throughput)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"=== Разбор скрипта: «{s.name}» (слот {s.slot}) ===");
        foreach (var n in s.nodes)
        {
            if (n == null) { sb.AppendLine("  • <пустой узел>"); continue; }
            string extra = n.category == NodeCategory.Effect ? $", Э{n.baseEnergy}" : "";
            sb.AppendLine($"  • [{Ru(n.category)}] {n.displayName} — С{n.complexity}{extra}");
        }
        int c = s.TotalComplexity();
        float cost = s.ComputeCost();
        int inst = s.ComputeInstability();
        bool valid = s.IsValid(throughput);
        sb.AppendLine($"  Сложность С = {c}  (ПС {throughput}) → {(c <= throughput ? "✓ влезает" : "✗ бюджет превышен")}");
        sb.AppendLine($"  Цена Э = {cost:0.##}   сток: {SinkText(s.sink)}");
        sb.AppendLine($"  Нестабильность Н = +{inst}");
        sb.AppendLine($"  Итог: скрипт {(valid ? "ВАЛИДЕН ✓" : "НЕ валиден ✗")}");
        return sb.ToString();
    }

    static string Ru(NodeCategory c)
    {
        switch (c)
        {
            case NodeCategory.Source: return "Источник";
            case NodeCategory.Form: return "Форма";
            case NodeCategory.Effect: return "Эффект";
            case NodeCategory.Logic: return "Логика";
            case NodeCategory.Modifier: return "Модификатор";
            default: return c.ToString();
        }
    }

    static string SinkText(SinkAllocation a)
    {
        var parts = new List<string>();
        if (a.self > 0f) parts.Add($"на себя {a.self * 100f:0}%");
        if (a.environment > 0f) parts.Add($"окружение {a.environment * 100f:0}%");
        if (a.debt > 0f) parts.Add($"долг {a.debt * 100f:0}%");
        if (a.reservoir > 0f) parts.Add($"резервуар {a.reservoir * 100f:0}%");
        return parts.Count > 0 ? string.Join(" + ", parts) : "не задан";
    }
}
#endif
