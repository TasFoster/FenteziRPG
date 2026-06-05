using System.Collections.Generic;

// Сегмент скрипта: одна Форма + её Эффекты/Модификаторы/условия. triggerLogic != null —
// сегмент порождается по триггеру (ПРИ попадании / СПУСТЯ t / ПРИ смерти) предыдущего.
public class SpellSegment
{
    public NodeSO form;
    public readonly List<NodeSO> effects = new List<NodeSO>();
    public readonly List<NodeSO> mods = new List<NodeSO>();
    public readonly List<NodeSO> conds = new List<NodeSO>(); // ЕСЛИ/ПОКА на этот сегмент
    public NodeSO trigger;                                   // null = первичный сегмент
}

// Разбирает плоскую цепочку узлов в Источник + список сегментов (первичный + под-формы).
// Грамматика: Источник глобален; каждая Форма открывает сегмент; Эффекты/Моды липнут к
// текущему сегменту; Логика-триггер перед Формой делает её под-сегментом (03 §12).
public static class SpellParser
{
    public static NodeSO Source(ScriptModel s)
    {
        foreach (var n in s.nodes) if (n != null && n.category == NodeCategory.Source) return n;
        return null;
    }

    public static List<SpellSegment> Parse(ScriptModel s)
    {
        var segs = new List<SpellSegment>();
        SpellSegment cur = null;
        NodeSO pending = null;
        foreach (var n in s.nodes)
        {
            if (n == null) continue;
            switch (n.category)
            {
                case NodeCategory.Source:
                    break;
                case NodeCategory.Form:
                    cur = new SpellSegment { form = n, trigger = pending };
                    pending = null;
                    segs.Add(cur);
                    break;
                case NodeCategory.Effect:
                    if (cur != null) cur.effects.Add(n);
                    break;
                case NodeCategory.Modifier:
                    if (cur != null) cur.mods.Add(n);
                    break;
                case NodeCategory.Logic:
                    if (IsTrigger(n.id)) pending = n;        // ждёт следующую Форму
                    else if (cur != null) cur.conds.Add(n);  // ЕСЛИ/ПОКА — на текущий сегмент
                    break;
            }
        }
        return segs;
    }

    public static bool IsTrigger(string id) =>
        id == "log_onhit" || id == "log_after" || id == "log_ondeath";
}
