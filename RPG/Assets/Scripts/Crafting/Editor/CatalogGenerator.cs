#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Генератор каталога нодов из таблиц 03_Механика_крафта.md §3–7.
// Создаёт/обновляет все ассеты-узлы разом — вручную 37 ассетов не плодим (04_План §4.1).
public static class CatalogGenerator
{
    const string Root = "Assets/Catalog";
    const string Folder = "Assets/Catalog/Nodes";

    [MenuItem("ИСТОК/Сгенерировать каталог нодов")]
    public static void Generate()
    {
        EnsureFolder(Root);
        EnsureFolder(Folder);

        var specs = BuildSpecs();
        int created = 0, updated = 0;
        foreach (var s in specs)
        {
            string path = $"{Folder}/{s.id}.asset";
            var node = AssetDatabase.LoadAssetAtPath<NodeSO>(path);
            bool isNew = node == null;
            if (isNew) node = ScriptableObject.CreateInstance<NodeSO>();
            Apply(node, s);
            if (isNew) { AssetDatabase.CreateAsset(node, path); created++; }
            else { EditorUtility.SetDirty(node); updated++; }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        BuildRuntimeCatalog();

        Debug.Log($"[ИСТОК] Каталог нодов готов: {specs.Count} узлов (новых {created}, обновлено {updated}) → {Folder}; индекс рантайма → Assets/Resources/NodeCatalog.asset");
    }

    // Собирает NodeCatalogSO в Resources со ссылками на все ноды — чтобы рантайм
    // (бой/верстак) грузил узлы по id через Resources.Load, без AssetDatabase.
    static void BuildRuntimeCatalog()
    {
        EnsureFolder("Assets/Resources");
        const string catPath = "Assets/Resources/NodeCatalog.asset";

        var catalog = AssetDatabase.LoadAssetAtPath<NodeCatalogSO>(catPath);
        bool isNew = catalog == null;
        if (isNew) catalog = ScriptableObject.CreateInstance<NodeCatalogSO>();

        catalog.nodes = new List<NodeSO>();
        foreach (var guid in AssetDatabase.FindAssets("t:NodeSO", new[] { Folder }))
        {
            var n = AssetDatabase.LoadAssetAtPath<NodeSO>(AssetDatabase.GUIDToAssetPath(guid));
            if (n != null) catalog.nodes.Add(n);
        }
        catalog.nodes.Sort((a, b) => a.category != b.category
            ? a.category.CompareTo(b.category)
            : a.complexity.CompareTo(b.complexity));

        if (isNew) AssetDatabase.CreateAsset(catalog, catPath);
        else EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
    }

    static List<NodeSpec> BuildSpecs()
    {
        var L = new List<NodeSpec>();

        // === Источники (§3.1 магические / §3.2 приземлённые) ===
        L.Add(Src("src_thermo",  "Термо",       2, "тепло ⇄ холод",        true));
        L.Add(Src("src_kinetic", "Кинетика",    2, "движение ⇄ инерция",   true));
        L.Add(Src("src_entropy", "Энтропия",    3, "порядок ⇄ распад",     true));
        L.Add(Src("src_chrono",  "Хроно",       4, "ускорить ⇄ замедлить", true));
        L.Add(Src("src_bio",     "Био",         3, "рост ⇄ увядание",      true));
        L.Add(Src("src_signal",  "Сигнал",      2, "раскрыть ⇄ скрыть",    true));
        L.Add(Src("src_body",    "Тело",        1, "стамина",              false));
        L.Add(Src("src_tool",    "Инструмент",  1, "заряд/прочность",      false));

        // === Формы (§4) ===
        L.Add(Form("form_self",       "На себя",              1));
        L.Add(Form("form_projectile", "Снаряд",               2));
        L.Add(Form("form_beam",       "Луч/Поток",            3));
        L.Add(Form("form_wave",       "Волна-AOE",            3));
        L.Add(Form("form_rune",       "Руна-ловушка",         2));
        L.Add(Form("form_shield",     "Купол/Щит",            3));
        L.Add(Form("form_bind",       "Привязка к существу",  2));
        L.Add(Form("form_drone",      "Дрон/Турель",          5));

        // === Эффекты (§5: С, База Э) ===
        L.Add(Eff("eff_push",       "Притянуть/Оттолкнуть",      1, 3));
        L.Add(Eff("eff_accelerate", "Разогнать",                 1, 4));
        L.Add(Eff("eff_reveal",     "Скрыть/Раскрыть",           2, 4));
        L.Add(Eff("eff_freeze",     "Заморозить/Застопорить",    2, 5));
        L.Add(Eff("eff_heal",       "Лечить/Ранить",             2, 6));
        L.Add(Eff("eff_dispel",     "Разорвать связь (диспел)",  3, 6));
        L.Add(Eff("eff_transmute",  "Преобразовать материю",     3, 8));

        // === Логика (§6) ===
        L.Add(Log("log_onhit",     "ПРИ попадании",       1));
        L.Add(Log("log_after",     "СПУСТЯ t",            1));
        L.Add(Log("log_if",        "ЕСЛИ состояние",      2));
        L.Add(Log("log_while",     "ПОКА удерживается",   2));
        L.Add(Log("log_ondeath",   "ПРИ смерти цели",     2));
        L.Add(Log("log_resonance", "ПРИ резонансе",       3));

        // === Модификаторы (§7: С, costMul, effectMul, instabilityMul) ===
        L.Add(Mod("mod_amplify",   "Усилить",          2, 1.5f, 1.5f, 1f));   // эффект×1.5, Цена×1.5
        L.Add(Mod("mod_focus",     "Фокус",            1, 1f,   1f,   1f));   // +дальность/точность, Цена та же
        L.Add(Mod("mod_split",     "Разделить на N",   2, 1f,   1f,   1f));   // Цена та же, делится по целям
        L.Add(Mod("mod_chain",     "Цепь",             3, 1f,   1f,   1f));   // +25% Цены за прыжок (chainJumps)
        L.Add(Mod("mod_echo",      "Эхо/Повтор",       3, 2f,   1f,   1f));   // каст дважды, Цена×2
        L.Add(Mod("mod_compress",  "Компрессия",       2, 1f,   1f,   1.5f)); // быстрее, Н +50%
        L.Add(Mod("mod_stabilize", "Стабилизатор",     2, 1f,   0.8f, 0.5f)); // эффект×0.8, Н×0.5

        return L;
    }

    // --- Хелперы-конструкторы спеков ---
    static NodeSpec Src(string id, string name, int c, string domain, bool magic) =>
        new NodeSpec { category = NodeCategory.Source, id = id, displayName = name, complexity = c, domain = domain, isMagic = magic };
    static NodeSpec Form(string id, string name, int c) =>
        new NodeSpec { category = NodeCategory.Form, id = id, displayName = name, complexity = c };
    static NodeSpec Eff(string id, string name, int c, int baseE) =>
        new NodeSpec { category = NodeCategory.Effect, id = id, displayName = name, complexity = c, baseEnergy = baseE };
    static NodeSpec Log(string id, string name, int c) =>
        new NodeSpec { category = NodeCategory.Logic, id = id, displayName = name, complexity = c };
    static NodeSpec Mod(string id, string name, int c, float cost, float eff, float inst) =>
        new NodeSpec { category = NodeCategory.Modifier, id = id, displayName = name, complexity = c, costMul = cost, effectMul = eff, instabilityMul = inst };

    static void Apply(NodeSO node, NodeSpec s)
    {
        node.category = s.category;
        node.id = s.id;
        node.displayName = s.displayName;
        node.complexity = s.complexity;
        node.domain = s.domain;
        node.isMagic = s.isMagic;
        node.baseEnergy = s.baseEnergy;
        node.costMul = s.costMul;
        node.effectMul = s.effectMul;
        node.instabilityMul = s.instabilityMul;
        node.description = Desc(s.id);
        node.name = s.id; // имя ассета = id
    }

    // Короткие игровые описания узлов (что даёт компонент) — для подсказок в верстаке.
    static string Desc(string id)
    {
        switch (id)
        {
            // Источники
            case "src_thermo":  return "Тепло/холод. Сток в окружение → наледь на полу.";
            case "src_kinetic": return "Движение/инерция. Сток → сдвиг и обрушение.";
            case "src_entropy": return "Порядок/распад. Сильнейший прирост Искажения в долг.";
            case "src_chrono":  return "Ускорить/замедлить время. Дорогой по С.";
            case "src_bio":     return "Рост/увядание. Цена на себя тратит HP.";
            case "src_signal":  return "Информация. Долг = «громкость наружу» (Иные).";
            case "src_body":    return "Тело: стамина, без долга и Искажения. Дёшево.";
            case "src_tool":    return "Инструмент: заряд гаджета. Без магической цены.";
            // Формы
            case "form_self":       return "Эффект на кастера (бафф, хил, аура).";
            case "form_projectile": return "Снаряд: летит, бьёт первую цель.";
            case "form_beam":       return "Луч: мгновенный прострел по линии, пробивает.";
            case "form_wave":       return "Волна-AOE: бьёт всех в радиусе вокруг точки.";
            case "form_rune":       return "Руна-ловушка: лежит и ждёт врага, затем срабатывает.";
            case "form_shield":     return "Купол/щит: барьер-зона на время.";
            case "form_bind":       return "Привязка: вешает эффект на цель-носитель.";
            case "form_drone":      return "Дрон/турель: автономный объект (дорого по С).";
            // Эффекты
            case "eff_push":       return "Притянуть/оттолкнуть: смещает цель (Э3).";
            case "eff_accelerate": return "Разогнать: прямой урон импульсом (Э4).";
            case "eff_reveal":     return "Скрыть/раскрыть: невидимость ⇄ разведка (Э4).";
            case "eff_freeze":     return "Заморозить: замедляет/стопорит цель (Э5).";
            case "eff_heal":       return "Лечить/ранить: хил или прямой урон по HP (Э6).";
            case "eff_dispel":     return "Диспел: снять бафф / вырезать узел чужого скрипта (Э6).";
            case "eff_transmute":  return "Преобразовать материю среды и целей (Э8).";
            // Логика
            case "log_onhit":     return "Триггер: при контакте снаряда/волны с целью.";
            case "log_after":     return "Триггер: спустя заданную задержку (таймер).";
            case "log_if":        return "Триггер: если цель/кастер в статусе.";
            case "log_while":     return "Триггер: пока удерживается кнопка.";
            case "log_ondeath":   return "Триггер: в момент гибели носителя (цепи).";
            case "log_resonance": return "Триггер: когда рядом активен твой скрипт домена.";
            // Модификаторы
            case "mod_amplify":   return "Усилить: эффект ×1.5, Цена ×1.5.";
            case "mod_focus":     return "Фокус: +дальность/точность, Цена не меняется.";
            case "mod_split":     return "Разделить на N: один эффект → N слабее по целям.";
            case "mod_chain":     return "Цепь: перескок по целям, +25% Цены за прыжок.";
            case "mod_echo":      return "Эхо: каст срабатывает дважды, Цена ×2.";
            case "mod_compress":  return "Компрессия: быстрее, но Нестабильность +50%.";
            case "mod_stabilize": return "Стабилизатор: эффект ×0.8, Нестабильность ×0.5.";
            default: return "";
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        string leaf = path.Substring(slash + 1);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    class NodeSpec
    {
        public NodeCategory category;
        public string id, displayName, domain;
        public int complexity, baseEnergy;
        public bool isMagic;
        public float costMul = 1f, effectMul = 1f, instabilityMul = 1f;
    }
}
#endif
