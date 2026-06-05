using UnityEngine;

// Категория узла языка скриптов «ИСТОК» (см. 03_Механика_крафта.md §1).
// Минимальный валидный скрипт = Source -> Form -> Effect; Logic/Modifier — опционально.
public enum NodeCategory
{
    Source,    // Источник — откуда энергия (задаёт домен и право сброса в долг)
    Form,      // Форма — как доставляется
    Effect,    // Эффект — что делает (задаёт Базу Э)
    Logic,     // Логика — когда срабатывает (триггеры)
    Modifier   // Модификатор — тонкая настройка (множители каста)
}

// Один компонент языка заклинаний. Ассеты-ноды генерируются из таблиц §3–7
// пунктом меню «ИСТОК/Сгенерировать каталог нодов» — вручную не плодим.
[CreateAssetMenu(fileName = "Node", menuName = "ИСТОК/Узел (NodeSO)")]
public class NodeSO : ScriptableObject
{
    [Header("Общее")]
    public NodeCategory category;
    public string id;            // стабильный идентификатор, напр. "src_thermo"
    public string displayName;   // отображаемое имя, напр. "Термо"
    public int complexity;       // Сложность С (бюджет ПС при сборке, §2.1)
    [TextArea] public string description; // короткое игровое описание: что даёт узел

    [Header("Источник")]
    public string domain;        // домен-пара, напр. "тепло ⇄ холод"
    public bool isMagic;         // магический Источник — можно сбросить Цену в долг

    [Header("Эффект")]
    public int baseEnergy;       // База Э (только для категории Effect, §5)

    [Header("Модификатор (множители каста; 1 = без изменений)")]
    public float costMul = 1f;        // множитель Цены Э
    public float effectMul = 1f;      // множитель силы эффекта (описательно)
    public float instabilityMul = 1f; // множитель Нестабильности Н
}
