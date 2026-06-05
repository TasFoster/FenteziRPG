using System.IO;
using UnityEngine;

// Лоадаут игрока: хранит сохраняемые определения (по id) и собирает из них рантайм-модели
// через каталог. Пишется/читается JSON в persistentDataPath (04_План §4.3).
public class Loadout : MonoBehaviour
{
    public LoadoutData data;

    NodeCatalogSO catalog;
    ScriptModel baseCast;
    ScriptModel[] slots;

    string SavePath => Path.Combine(Application.persistentDataPath, "istok_loadout.json");

    public ScriptModel BaseCast => baseCast;
    public LoadoutData Data => data;
    public int SlotCount => slots != null ? slots.Length : 0;
    public ScriptModel Slot(int i) => (slots != null && i >= 0 && i < slots.Length) ? slots[i] : null;

    void Awake()
    {
        catalog = NodeCatalogSO.Instance;
        if (catalog == null)
            Debug.LogError("[ИСТОК] NodeCatalog.asset не найден в Resources. Меню ИСТОК → «Сгенерировать каталог нодов».");
        Load();
        Rebuild();
    }

    // Пересобирает рантайм-модели из определений (после правок в верстаке).
    public void Rebuild()
    {
        if (data == null) data = LoadoutData.CreateDefault();
        baseCast = data.baseCast != null ? data.baseCast.ToModel(catalog) : null;
        slots = new ScriptModel[data.slots.Count];
        for (int i = 0; i < data.slots.Count; i++) slots[i] = data.slots[i].ToModel(catalog);
    }

    public void Save()
    {
        try
        {
            File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            Debug.Log($"[ИСТОК] Лоадаут сохранён → {SavePath}");
        }
        catch (System.Exception e) { Debug.LogWarning($"[ИСТОК] Сохранение лоадаута не удалось: {e.Message}"); }
    }

    public void Load()
    {
        try
        {
            if (File.Exists(SavePath))
                data = JsonUtility.FromJson<LoadoutData>(File.ReadAllText(SavePath));
        }
        catch (System.Exception e) { Debug.LogWarning($"[ИСТОК] Загрузка лоадаута не удалась: {e.Message}"); }

        if (data == null || data.baseCast == null || data.slots == null || data.slots.Count == 0)
            data = LoadoutData.CreateDefault();
    }
}
