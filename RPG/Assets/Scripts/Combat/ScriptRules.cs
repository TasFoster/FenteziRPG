using System.Collections.Generic;

// Грамматика сборки скрипта (правила глифов). Возвращает ошибки (блокируют каст) и
// предупреждения (не блокируют). См. 03_Механика_крафта.md §12. Единый источник правил
// для ScriptModel.IsValid, верстака и Caster.
public static class ScriptRules
{
    public class Result
    {
        public readonly List<string> errors = new List<string>();
        public readonly List<string> warnings = new List<string>();
        public bool Valid => errors.Count == 0;
    }

    public static Result Check(ScriptModel s, int ps)
    {
        var r = new Result();
        if (s == null || s.nodes.Count == 0) { r.errors.Add("пусто"); return r; }

        int src = Count(s, NodeCategory.Source);
        int frm = Count(s, NodeCategory.Form);
        int eff = Count(s, NodeCategory.Effect);

        // --- Структура: ровно 1 Источник; ≥1 Форма; ≥1 Эффект (§1, §12) ---
        // Эффекты складываются (стек), формы могут множиться под-формами по логике.
        if (src == 0) r.errors.Add("нет Источника");
        else if (src > 1) r.errors.Add("лишний Источник (нужен ровно 1 на скрипт)");
        if (frm == 0) r.errors.Add("нет Формы");
        if (eff == 0) r.errors.Add("нет Эффекта");

        // --- Бюджет ---
        int c = s.TotalComplexity();
        if (c > ps) r.errors.Add($"С{c} > ПС{ps}");

        var source = First(s, NodeCategory.Source);

        // --- Источник × Сток: приземлённые (Тело/Инструмент) не сбрасывают в долг ---
        if (source != null && !source.isMagic && s.sink.debt > 0.001f)
            r.errors.Add($"{source.displayName}: нельзя в долг (нет Искажения)");

        // --- Структура под-форм: каждая лишняя Форма должна порождаться триггером ---
        int triggers = CountTriggers(s);
        if (frm > 1 && triggers < frm - 1)
            r.warnings.Add("под-форма без триггера (ПРИ попадании / СПУСТЯ t / ПРИ смерти)");
        if (triggers > 0 && frm == 1)
            r.warnings.Add("триггер задан, но под-формы нет");

        // --- Сток: сумма долей ---
        float tot = s.sink.Total;
        if (tot < 0.99f || tot > 1.01f)
            r.warnings.Add($"сумма стоков {tot:0.##} ≠ 1.0");

        // --- Мягкие подсказки совместимости ---
        if (HasNode(s, "log_resonance"))
            r.warnings.Add("«ПРИ резонансе» требует второй активный скрипт домена");

        return r;
    }

    static int Count(ScriptModel s, NodeCategory cat)
    {
        int n = 0;
        foreach (var node in s.nodes) if (node != null && node.category == cat) n++;
        return n;
    }

    static int CountTriggers(ScriptModel s)
    {
        int n = 0;
        foreach (var node in s.nodes)
            if (node != null && node.category == NodeCategory.Logic && SpellParser.IsTrigger(node.id)) n++;
        return n;
    }

    static NodeSO First(ScriptModel s, NodeCategory cat)
    {
        foreach (var node in s.nodes) if (node != null && node.category == cat) return node;
        return null;
    }

    static bool HasNode(ScriptModel s, string id)
    {
        foreach (var node in s.nodes) if (node != null && node.id == id) return true;
        return false;
    }
}
