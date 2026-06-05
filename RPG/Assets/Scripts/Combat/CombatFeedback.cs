using System.Collections.Generic;
using UnityEngine;

// Боевая обратная связь (IMGUI): всплывающие числа урона над целью + HP-бары над врагами.
// Подписывается на Health.OnDamaged. Проецирует мировые точки в экран (WorldToScreenPoint).
// Временное решение на IMGUI; чистый uGUI/world-space — задача Фазы 6.
public class CombatFeedback : MonoBehaviour
{
    class Popup { public Vector3 world; public float amount; public float age; }

    public float popupLifetime = 0.9f;
    public float popupRise = 1.4f;

    readonly List<Popup> popups = new List<Popup>();
    readonly List<Health> tracked = new List<Health>();

    Camera cam;
    Texture2D px;
    GUIStyle dmgStyle, hpStyle;

    void Awake()
    {
        px = new Texture2D(1, 1);
        px.SetPixel(0, 0, Color.white);
        px.Apply();
    }

    void Start()
    {
        cam = Camera.main;
        Rescan();
    }

    // Пересобрать список целей и подписки (например, после добавления врагов).
    public void Rescan()
    {
        foreach (var h in tracked) if (h != null) h.OnDamaged -= OnDamaged;
        tracked.Clear();
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            tracked.Add(h);
            h.OnDamaged += OnDamaged;
        }
    }

    void OnDestroy()
    {
        foreach (var h in tracked) if (h != null) h.OnDamaged -= OnDamaged;
    }

    void OnDamaged(Health h, float amount)
    {
        if (h.team != Team.Enemy) return; // показываем урон, который игрок наносит врагам
        popups.Add(new Popup { world = h.transform.position + Vector3.up * 1.6f, amount = amount });
    }

    void Update()
    {
        for (int i = popups.Count - 1; i >= 0; i--)
        {
            popups[i].age += Time.deltaTime;
            if (popups[i].age >= popupLifetime) popups.RemoveAt(i);
        }
    }

    void OnGUI()
    {
        if (GameMode.WorkbenchOpen) return; // не рисуем HP-бары/урон поверх верстака
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (dmgStyle == null)
        {
            dmgStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            hpStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleCenter };
        }

        // HP-бары над живыми врагами.
        foreach (var h in tracked)
        {
            if (h == null || h.IsDead || h.team != Team.Enemy) continue;
            Vector3 sp = cam.WorldToScreenPoint(h.transform.position + Vector3.up * 1.3f);
            if (sp.z <= 0f) continue;
            float gx = sp.x, gy = Screen.height - sp.y;
            const float w = 56f, hgt = 7f;
            var bar = new Rect(gx - w / 2f, gy - hgt, w, hgt);
            DrawBar(bar, h.Fraction, Color.Lerp(new Color(0.85f, 0.2f, 0.2f), new Color(0.35f, 0.85f, 0.35f), h.Fraction));
            GUI.Label(new Rect(gx - 30f, gy - hgt - 15f, 60f, 14f),
                $"{Mathf.CeilToInt(h.currentHP)}/{Mathf.CeilToInt(h.maxHP)}", hpStyle);
        }

        // Всплывающие числа урона.
        foreach (var p in popups)
        {
            float t = p.age / popupLifetime;
            Vector3 sp = cam.WorldToScreenPoint(p.world + Vector3.up * (popupRise * t));
            if (sp.z <= 0f) continue;
            var prev = GUI.color;
            GUI.color = new Color(1f, 0.85f, 0.3f, 1f - t);
            GUI.Label(new Rect(sp.x - 40f, (Screen.height - sp.y) - 16f, 80f, 22f),
                Mathf.RoundToInt(p.amount).ToString(), dmgStyle);
            GUI.color = prev;
        }
    }

    void DrawBar(Rect r, float frac, Color c)
    {
        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(r, px);
        GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), px);
        GUI.color = prev;
    }
}
