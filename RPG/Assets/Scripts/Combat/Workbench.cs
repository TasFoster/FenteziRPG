using UnityEngine;
using UnityEngine.InputSystem;

// Игровой верстак-оверлей (IMGUI). Tab переключает арена ⇄ верстак. Редактирует лоадаут
// (по id узлов), показывает live С/Э/Н, сохраняет в JSON. Замыкает петлю (04_План Фаза 4).
public class Workbench : MonoBehaviour
{
    Loadout loadout;
    Caster caster;
    NodeCatalogSO catalog;

    int selected = 0; // -1 = базовый каст, 0..n = слоты
    Vector2 scrollPalette, scrollChain;
    readonly bool[] foldout = { true, true, true, true, true };
    Texture2D px;
    GUIStyle header, sub, wrap, tip;

    void Awake()
    {
        loadout = FindFirstObjectByType<Loadout>();
        caster = FindFirstObjectByType<Caster>();
        catalog = NodeCatalogSO.Instance;
        px = new Texture2D(1, 1); px.SetPixel(0, 0, Color.white); px.Apply();
    }

    void Update()
    {
        if (GameMode.RadialOpen) return; // пока открыто колесо выбора — Tab игнорируем
        var kb = Keyboard.current;
        if (kb != null && kb.tabKey.wasPressedThisFrame) Toggle();
    }

    void Toggle()
    {
        GameMode.WorkbenchOpen = !GameMode.WorkbenchOpen;
        if (GameMode.WorkbenchOpen) { Cursor.visible = true; Cursor.lockState = CursorLockMode.None; }
        else if (loadout != null) { loadout.Rebuild(); loadout.Save(); } // выход — фиксируем лоадаут
    }

    ScriptDefinition Current()
    {
        var d = loadout.Data;
        if (selected < 0) return d.baseCast;
        return (selected >= 0 && selected < d.slots.Count) ? d.slots[selected] : null;
    }

    void OnGUI()
    {
        if (!GameMode.WorkbenchOpen || loadout == null || catalog == null) return;
        if (header == null)
        {
            header = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            sub = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            wrap = new GUIStyle(GUI.skin.label) { wordWrap = true };
            tip = new GUIStyle(GUI.skin.label) { wordWrap = true, fontStyle = FontStyle.Italic };
        }

        float W = Mathf.Min(740f, Screen.width - 40f);
        float H = Mathf.Min(580f, Screen.height - 40f);
        var area = new Rect((Screen.width - W) / 2f, (Screen.height - H) / 2f, W, H);

        var prev = GUI.color; GUI.color = new Color(0f, 0f, 0f, 0.88f); GUI.DrawTexture(area, px); GUI.color = prev;
        GUILayout.BeginArea(new Rect(area.x + 14f, area.y + 12f, area.width - 28f, area.height - 24f));

        GUILayout.Label("ВЕРСТАК — сборка скриптов   (Tab — выйти на арену)", header);

        // Выбор слота.
        GUILayout.BeginHorizontal();
        if (SlotButton("Базовый (ЛКМ)", selected == -1)) selected = -1;
        var data = loadout.Data;
        for (int i = 0; i < data.slots.Count; i++)
            if (SlotButton($"Слот {i + 1} [{data.slots[i].nodeIds.Count}]", selected == i)) selected = i;
        GUILayout.EndHorizontal();

        var def = Current();
        if (def == null) { GUILayout.Label("— слот недоступен —"); GUILayout.EndArea(); return; }

        int ps = caster != null ? caster.Throughput : 12;
        var model = def.ToModel(catalog);

        GUILayout.Space(8f);
        GUILayout.BeginHorizontal();

        // ЛЕВО: цепочка + расчёт + сток.
        GUILayout.BeginVertical(GUILayout.Width((area.width - 28f) * 0.52f));
        GUILayout.Label("Имя:");
        def.name = GUILayout.TextField(def.name ?? "", GUILayout.Width(280f));

        GUILayout.Space(4f);
        GUILayout.Label("Цепочка узлов:");
        int removeAt = -1;
        // Цепочка в скролле фикс-высоты — длинная сборка не выдавливает нижние кнопки.
        scrollChain = GUILayout.BeginScrollView(scrollChain, GUILayout.Height(120f));
        for (int i = 0; i < def.nodeIds.Count; i++)
        {
            var n = catalog.Get(def.nodeIds[i]);
            GUILayout.BeginHorizontal();
            string txt = n != null
                ? $"[{Ru(n.category)}] {n.displayName}  С{n.complexity}{(n.category == NodeCategory.Effect ? "  Э" + n.baseEnergy : "")}"
                : def.nodeIds[i];
            GUILayout.Label(new GUIContent(txt, n != null ? n.description : ""));
            if (GUILayout.Button("✕", GUILayout.Width(26f))) removeAt = i;
            GUILayout.EndHorizontal();
        }
        GUILayout.EndScrollView();
        if (removeAt >= 0) def.nodeIds.RemoveAt(removeAt);

        GUILayout.Space(6f);
        int c = model.TotalComplexity();
        GUILayout.Label($"Сложность С = {c} / ПС {ps}   {(c <= ps ? "✓ влезает" : "✗ бюджет превышен")}");
        GUILayout.Label($"Цена Э = {model.ComputeCost():0.#}");
        GUILayout.Label($"Нестабильность Н = +{model.ComputeInstability()}");
        GUILayout.Label(SpellText.Validity(model, ps));

        GUILayout.Space(4f);
        GUILayout.Label("Что собрано:", sub);
        GUILayout.Label(SpellText.Summary(model), wrap);

        GUILayout.Space(6f);
        GUILayout.Label("Дефолт-сток (доли):");
        def.sinkSelf = Slider("на себя", def.sinkSelf);
        def.sinkEnvironment = Slider("в окружение", def.sinkEnvironment);
        def.sinkDebt = Slider("в долг", def.sinkDebt);
        def.sinkReservoir = Slider("резервуар", def.sinkReservoir);
        GUILayout.EndVertical();

        // ПРАВО: палитра.
        GUILayout.BeginVertical();
        GUILayout.Label("Палитра (клик — добавить):");
        scrollPalette = GUILayout.BeginScrollView(scrollPalette, GUILayout.Height(330f));
        for (int cat = 0; cat < 5; cat++)
        {
            var category = (NodeCategory)cat;
            foldout[cat] = GUILayout.Toggle(foldout[cat], "  " + Ru(category));
            if (!foldout[cat]) continue;
            foreach (var n in catalog.nodes)
            {
                if (n == null || n.category != category) continue;
                if (GUILayout.Button(new GUIContent($"+  {n.displayName}   С{n.complexity}", n.description)))
                    def.nodeIds.Add(n.id);
            }
        }
        GUILayout.EndScrollView();
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Сохранить (JSON)")) { loadout.Rebuild(); loadout.Save(); }
        if (GUILayout.Button("Очистить слот")) def.nodeIds.Clear();
        if (GUILayout.Button("На арену (Tab)")) Toggle();
        GUILayout.EndHorizontal();

        // Описание узла под курсором (наведи на кнопку палитры или узел цепочки).
        GUILayout.Space(2f);
        GUILayout.Label(string.IsNullOrEmpty(GUI.tooltip) ? "↑ наведи на узел — покажу, что он даёт" : "ⓘ " + GUI.tooltip, tip);

        GUILayout.EndArea();

        // Любая правка тут же отражается на арене (модели пересобираются из определений).
        loadout.Rebuild();
    }

    bool SlotButton(string label, bool on)
    {
        var prev = GUI.backgroundColor;
        if (on) GUI.backgroundColor = new Color(0.4f, 0.7f, 1f);
        bool r = GUILayout.Button(label);
        GUI.backgroundColor = prev;
        return r;
    }

    float Slider(string label, float v)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(96f));
        v = GUILayout.HorizontalSlider(v, 0f, 1f, GUILayout.Width(150f));
        GUILayout.Label(v.ToString("0.00"), GUILayout.Width(42f));
        GUILayout.EndHorizontal();
        return v;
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
