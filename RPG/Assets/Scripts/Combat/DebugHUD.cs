using UnityEngine;

// Экранный отладочный HUD на IMGUI: бар Нестабильности с порогами 50/80/100,
// HP игрока, последний каст и подсказки управления. Чистый uGUI/TMP — задача Фазы 6.
public class DebugHUD : MonoBehaviour
{
    InstabilitySystem instab;
    Health playerHealth;
    Caster caster;
    Texture2D px;
    GUIStyle label;

    void Awake()
    {
        px = new Texture2D(1, 1);
        px.SetPixel(0, 0, Color.white);
        px.Apply();
    }

    void Acquire()
    {
        if (caster == null) caster = FindFirstObjectByType<Caster>();
        if (caster != null)
        {
            if (instab == null) instab = caster.GetComponent<InstabilitySystem>();
            if (playerHealth == null) playerHealth = caster.GetComponent<Health>();
        }
    }

    void OnGUI()
    {
        if (GameMode.WorkbenchOpen) return; // в верстаке HUD не показываем
        Acquire();
        if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };

        float x = 16f, y = 16f, w = 340f;

        if (instab != null)
        {
            GUI.Label(new Rect(x, y, w + 80f, 20f),
                $"Нестабильность: {Mathf.RoundToInt(instab.value)} / 100 — {instab.TierLabel}", label);
            y += 22f;
            var bar = new Rect(x, y, w, 18f);
            DrawBar(bar, instab.value / 100f, TierColor(instab));
            DrawTick(bar, 0.5f); DrawTick(bar, 0.8f);
            y += 30f;
        }

        if (playerHealth != null)
        {
            GUI.Label(new Rect(x, y, w, 20f),
                $"HP: {Mathf.CeilToInt(playerHealth.currentHP)} / {Mathf.CeilToInt(playerHealth.maxHP)}", label);
            y += 22f;
            DrawBar(new Rect(x, y, w, 16f), playerHealth.Fraction, new Color(0.85f, 0.25f, 0.25f));
            y += 28f;
        }

        if (!string.IsNullOrEmpty(Caster.LastCast))
            GUI.Label(new Rect(x, y, w + 120f, 20f), Caster.LastCast, label);

        const string help = "ЛКМ — базовый каст  ·  1 — Морозный шип  ·  Shift+каст — редирект в среду  ·  Space — рывок  ·  G — +25 Н (тест)  ·  Tab — верстак";
        GUI.Label(new Rect(x, Screen.height - 26f, Screen.width - 32f, 22f), help);
    }

    void DrawBar(Rect r, float frac, Color c)
    {
        var prev = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(r, px);
        GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), px);
        GUI.color = prev;
    }

    void DrawTick(Rect r, float f)
    {
        var prev = GUI.color;
        GUI.color = Color.black;
        GUI.DrawTexture(new Rect(r.x + r.width * f, r.y, 2f, r.height), px);
        GUI.color = prev;
    }

    Color TierColor(InstabilitySystem i) =>
        i.CurrentTier == InstabilitySystem.Tier.Overheat ? new Color(1f, 0.3f, 0f) :
        i.CurrentTier == InstabilitySystem.Tier.Resonance ? new Color(1f, 0.85f, 0f) :
        new Color(0.3f, 0.7f, 1f);
}
