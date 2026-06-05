#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Песочница верстака в редакторе: ручная сборка произвольного скрипта из каталога нодов
// с живым пересчётом С / Э / Н / валидности. Временный инструмент для проверки ощущения
// от крафта до полноценного игрового верстак-оверлея (04_План Фаза 4).
public class CraftSandboxWindow : EditorWindow
{
    const string Folder = "Assets/Catalog/Nodes";

    [MenuItem("ИСТОК/Верстак (песочница)")]
    public static void Open()
    {
        var w = GetWindow<CraftSandboxWindow>("Верстак ИСТОК");
        w.minSize = new Vector2(400, 520);
        w.Reload();
    }

    readonly List<NodeSO> catalog = new List<NodeSO>();
    ScriptModel script = new ScriptModel { name = "Песочница", sink = SinkAllocation.ToEnvironment };
    int throughput = 12;
    Vector2 scroll;
    readonly bool[] foldout = { true, true, true, true, true };

    void OnEnable() { Reload(); }

    void Reload()
    {
        catalog.Clear();
        if (!AssetDatabase.IsValidFolder(Folder)) return;
        foreach (var guid in AssetDatabase.FindAssets("t:NodeSO", new[] { Folder }))
        {
            var n = AssetDatabase.LoadAssetAtPath<NodeSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (n != null) catalog.Add(n);
        }
        catalog.Sort((a, b) => a.category != b.category
            ? a.category.CompareTo(b.category)
            : a.complexity.CompareTo(b.complexity));
    }

    void OnGUI()
    {
        if (catalog.Count == 0)
        {
            EditorGUILayout.HelpBox("Каталог пуст. Сначала: меню ИСТОК → «Сгенерировать каталог нодов».", MessageType.Warning);
            if (GUILayout.Button("Обновить")) Reload();
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);

        // === Текущий скрипт ===
        EditorGUILayout.LabelField("Скрипт", EditorStyles.boldLabel);
        script.name = EditorGUILayout.TextField("Имя", script.name);
        throughput = EditorGUILayout.IntField("ПС (бюджет)", throughput);

        if (script.nodes.Count == 0)
            EditorGUILayout.HelpBox("Цепочка пуста. Минимум валидного: Источник + Форма + Эффект.", MessageType.Info);

        int removeAt = -1;
        for (int i = 0; i < script.nodes.Count; i++)
        {
            var n = script.nodes[i];
            EditorGUILayout.BeginHorizontal();
            string extra = n.category == NodeCategory.Effect ? $"  Э{n.baseEnergy}" : "";
            EditorGUILayout.LabelField($"[{Ru(n.category)}] {n.displayName}   С{n.complexity}{extra}");
            if (GUILayout.Button("✕", GUILayout.Width(26))) removeAt = i;
            EditorGUILayout.EndHorizontal();
        }
        if (removeAt >= 0) script.nodes.RemoveAt(removeAt);
        if (script.nodes.Count > 0 && GUILayout.Button("Очистить цепочку")) script.nodes.Clear();

        EditorGUILayout.Space();

        // === Сток Цены (закон сохранения, §2.2) ===
        EditorGUILayout.LabelField("Сток Цены (доли, сумма = 1)", EditorStyles.boldLabel);
        var s = script.sink;
        s.self        = EditorGUILayout.Slider("На себя",       s.self,        0f, 1f);
        s.environment = EditorGUILayout.Slider("В окружение",   s.environment, 0f, 1f);
        s.debt        = EditorGUILayout.Slider("В долг",        s.debt,        0f, 1f);
        s.reservoir   = EditorGUILayout.Slider("Из резервуара", s.reservoir,   0f, 1f);
        script.sink = s;
        if (Mathf.Abs(s.Total - 1f) > 0.01f)
            EditorGUILayout.HelpBox($"Сумма долей = {s.Total:0.##} (должна быть 1.0). Долг и резервуар не дают Н.", MessageType.Warning);

        if (script.nodes.Any(n => n.id == "mod_chain"))
            script.chainJumps = EditorGUILayout.IntField("Прыжки «Цепи»", script.chainJumps);

        EditorGUILayout.Space();

        // === Живой расчёт (§8) ===
        int c = script.TotalComplexity();
        float cost = script.ComputeCost();
        int inst = script.ComputeInstability();
        bool valid = script.IsValid(throughput);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField($"Сложность С = {c} / ПС {throughput}    {(c <= throughput ? "✓ влезает" : "✗ бюджет превышен")}");
        EditorGUILayout.LabelField($"Цена Э = {cost:0.##}");
        EditorGUILayout.LabelField($"Нестабильность Н = +{inst}    {InstabilityTier(inst)}");
        EditorGUILayout.LabelField($"Скрипт: {(valid ? "ВАЛИДЕН ✓" : "НЕ валиден ✗")}");
        EditorGUILayout.EndVertical();

        if (GUILayout.Button("Напечатать разбор в консоль"))
            Debug.Log(CraftRunner.Report(script, throughput));

        EditorGUILayout.Space();

        // === Палитра узлов ===
        EditorGUILayout.LabelField("Палитра узлов (клик — добавить)", EditorStyles.boldLabel);
        for (int cat = 0; cat < 5; cat++)
        {
            var category = (NodeCategory)cat;
            foldout[cat] = EditorGUILayout.Foldout(foldout[cat], Ru(category), true);
            if (!foldout[cat]) continue;
            foreach (var n in catalog.Where(x => x.category == category))
            {
                string extra = n.category == NodeCategory.Effect ? $"  Э{n.baseEnergy}" : "";
                if (GUILayout.Button($"+  {n.displayName}    С{n.complexity}{extra}"))
                    script.nodes.Add(n);
            }
        }

        EditorGUILayout.EndScrollView();
    }

    // Пороги Нестабильности (§2.3) для подсказки в песочнице.
    static string InstabilityTier(int n)
    {
        if (n >= 100) return "→ Срыв!";
        if (n >= 80) return "(Перегрев)";
        if (n >= 50) return "(Резонанс)";
        return "(Стабильно)";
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
}
#endif
