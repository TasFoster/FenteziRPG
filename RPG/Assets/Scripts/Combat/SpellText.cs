using System.Collections.Generic;
using System.Text;

// Генерирует читаемую сводку собранного скрипта — «что ты собрал».
public static class SpellText
{
    public static string Summary(ScriptModel s)
    {
        if (s == null || s.nodes.Count == 0) return "Пусто — добавь Источник, Форму и Эффект.";

        NodeSO src = SpellParser.Source(s);
        var segs = SpellParser.Parse(s);
        if (segs.Count == 0) return "Нет Формы — добавь форму доставки.";

        var sb = new StringBuilder();
        var primary = segs[0];
        sb.Append(primary.form != null ? FormPhrase(primary.form.id) : "Скрипт");
        if (src != null) sb.Append(" [").Append(src.displayName).Append("]");
        sb.Append(": ").Append(EffectsPhrase(primary.effects));
        string m0 = ModsPhrase(primary.mods);
        if (m0.Length > 0) sb.Append(" + ").Append(m0);

        // Под-формы по триггеру.
        for (int i = 1; i < segs.Count; i++)
        {
            var sub = segs[i];
            sb.Append(". ").Append(TriggerPhrase(sub.trigger))
              .Append(" → ").Append(FormPhrase(sub.form != null ? sub.form.id : ""))
              .Append(": ").Append(EffectsPhrase(sub.effects));
        }

        sb.Append(". Сток: ").Append(SinkPhrase(s.sink, src)).Append(".");
        return sb.ToString();
    }

    static string EffectsPhrase(List<NodeSO> effects)
    {
        if (effects == null || effects.Count == 0) return "(эффект не выбран)";
        var parts = new List<string>();
        foreach (var e in effects) if (e != null) parts.Add(EffectPhrase(e.id));
        return string.Join(" + ", parts);
    }

    static string ModsPhrase(List<NodeSO> mods)
    {
        if (mods == null) return "";
        var parts = new List<string>();
        foreach (var n in mods) if (n != null) parts.Add(n.displayName.ToLower());
        return string.Join(", ", parts);
    }

    static string TriggerPhrase(NodeSO trig)
    {
        if (trig == null) return "затем";
        switch (trig.id)
        {
            case "log_onhit": return "при попадании";
            case "log_after": return "спустя время";
            case "log_ondeath": return "при смерти цели";
            default: return trig.displayName;
        }
    }

    public static string Validity(ScriptModel s, int ps)
    {
        var r = ScriptRules.Check(s, ps);
        if (!r.Valid) return "НЕ валиден ✗ — " + string.Join("; ", r.errors);
        return r.warnings.Count > 0 ? "ВАЛИДЕН ✓  (⚠ " + string.Join("; ", r.warnings) + ")" : "ВАЛИДЕН ✓";
    }

    static string FormPhrase(string id)
    {
        switch (id)
        {
            case "form_self": return "Эффект на себя";
            case "form_projectile": return "Снаряд";
            case "form_beam": return "Луч";
            case "form_wave": return "Волна по площади";
            case "form_rune": return "Руна-ловушка";
            case "form_shield": return "Щит-купол";
            case "form_bind": return "Привязка к цели";
            case "form_drone": return "Дрон";
            default: return "Скрипт";
        }
    }

    static string EffectPhrase(string id)
    {
        switch (id)
        {
            case "eff_push": return "толкает цель";
            case "eff_accelerate": return "наносит урон";
            case "eff_reveal": return "раскрывает/скрывает";
            case "eff_freeze": return "замораживает (замедляет) цель";
            case "eff_heal": return "лечит/ранит по HP";
            case "eff_dispel": return "разрывает связь (диспел)";
            case "eff_transmute": return "преобразует материю";
            default: return "—";
        }
    }

    static string Mods(ScriptModel s)
    {
        var list = new List<string>();
        foreach (var n in s.nodes)
            if (n != null && n.category == NodeCategory.Modifier) list.Add(n.displayName.ToLower());
        return string.Join(", ", list);
    }

    static string SinkPhrase(SinkAllocation a, NodeSO src)
    {
        var list = new List<string>();
        if (a.self > 0f) list.Add($"на себя {a.self * 100f:0}% (урон/отдача)");
        if (a.environment > 0f) list.Add($"в окружение {a.environment * 100f:0}%{EnvHint(src)}");
        if (a.debt > 0f) list.Add($"в долг {a.debt * 100f:0}% (Искажение)");
        if (a.reservoir > 0f) list.Add($"резервуар {a.reservoir * 100f:0}%");
        return list.Count > 0 ? string.Join(" + ", list) : "не задан";
    }

    static string EnvHint(NodeSO src)
    {
        if (src == null) return "";
        if (src.id == "src_thermo") return " → наледь";
        if (src.id == "src_kinetic") return " → сдвиг";
        return "";
    }

    static NodeSO First(ScriptModel s, NodeCategory c)
    {
        foreach (var n in s.nodes) if (n != null && n.category == c) return n;
        return null;
    }
}
