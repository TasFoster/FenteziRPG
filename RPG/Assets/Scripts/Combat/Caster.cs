using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Ядро каста. Разбирает скрипт в Источник + сегменты (SpellParser): первичная Форма со
// стеком Эффектов, плюс под-формы, порождаемые логикой (ПРИ попадании / СПУСТЯ t / ПРИ
// смерти). ЛКМ — базовый каст, цифры 1..4 — слоты. Цена × тир Н → стоки → Форма.
[RequireComponent(typeof(Loadout))]
public class Caster : MonoBehaviour
{
    [Header("Параметры")]
    public int throughput = 12;
    public float castHeight = 1.0f;
    public float projectileSpeed = 16f;
    public float globalCooldown = 0.22f;
    public float waveRadius = 4f;
    public float selfNovaRadius = 3.5f;
    public float afterDelay = 1.5f; // задержка узла «СПУСТЯ t»

    public static string LastCast = "";

    Loadout loadout;
    InstabilitySystem instability;
    Health health;
    EnvironmentSystem environment;
    Camera cam;
    float cooldown;

    // UX каста: ЛКМ — базовый, ПКМ — выбранный доп.слот, Left Alt — колесо выбора (пауза).
    int selectedSlot = 0;
    bool wheelOpen;
    int hoveredSlot = -1;

    public bool RedirectHeld { get; private set; }
    public int Throughput => throughput;

    void Awake()
    {
        loadout = GetComponent<Loadout>();
        instability = GetComponent<InstabilitySystem>();
        health = GetComponent<Health>();
        environment = FindFirstObjectByType<EnvironmentSystem>();
        cam = Camera.main;
    }

    public void RefreshEnvironment() => environment = FindFirstObjectByType<EnvironmentSystem>();

    // Страховка: не оставляем мир на паузе при выходе из Play / отключении (timeScale в
    // редакторе переживает Play-сессию — иначе следующий запуск стартует замороженным).
    void OnDisable()
    {
        if (wheelOpen)
        {
            wheelOpen = false;
            GameMode.RadialOpen = false;
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        cooldown -= Time.deltaTime;
        var kb = Keyboard.current; var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // === Колесо выбора доп.спела (Left Alt) — мир на паузе ===
        // Обрабатываем ПЕРВЫМ, до любых early-return, чтобы колесо гарантированно закрывалось.
        if (wheelOpen)
        {
            UpdateWheelHover(mouse);
            if (!kb.leftAltKey.isPressed) CloseWheel(true); // отпустил Alt → выбрал наведённый
            return;                                          // в режиме выбора каст не идёт
        }

        if (GameMode.WorkbenchOpen) return;
        if (instability != null && instability.IsStunned) return;

        if (kb.leftAltKey.wasPressedThisFrame && Time.timeScale > 0f) { OpenWheel(); return; }

        RedirectHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

        // Быстрый выбор доп.слота цифрами 1..4 (без каста).
        if (kb.digit1Key.wasPressedThisFrame) SelectSlot(0);
        else if (kb.digit2Key.wasPressedThisFrame) SelectSlot(1);
        else if (kb.digit3Key.wasPressedThisFrame) SelectSlot(2);
        else if (kb.digit4Key.wasPressedThisFrame) SelectSlot(3);

        if (cooldown <= 0f)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                TryCast(loadout.BaseCast, RedirectHeld);                       // ЛКМ — базовый
            else if (mouse.rightButton.wasPressedThisFrame)
                TryCast(loadout.Slot(selectedSlot), RedirectHeld);             // ПКМ — доп.слот
        }

        // Тест-аид: G добавляет Н, чтобы проверить порог Срыва.
        if (kb.gKey.wasPressedThisFrame && instability != null) instability.Add(25f);
    }

    // === Колесо выбора доп.спела ===
    void OpenWheel()
    {
        wheelOpen = true;
        GameMode.RadialOpen = true;
        hoveredSlot = selectedSlot;
        Time.timeScale = 0f; // весь мир замирает, пока выбираем
    }

    void CloseWheel(bool commit)
    {
        if (commit) SelectSlot(hoveredSlot);
        wheelOpen = false;
        GameMode.RadialOpen = false;
        Time.timeScale = 1f;
    }

    void SelectSlot(int i)
    {
        int n = loadout != null ? loadout.SlotCount : 0;
        if (i < 0 || i >= n) return;
        selectedSlot = i;
        var s = loadout.Slot(i);
        string nm = (s != null && s.nodes.Count > 0) ? s.name : "пусто";
        LastCast = $"Доп.слот {i + 1}: «{nm}» (ПКМ)";
    }

    void UpdateWheelHover(Mouse mouse)
    {
        int n = Mathf.Min(4, loadout != null ? loadout.SlotCount : 0);
        if (n <= 0) { hoveredSlot = -1; return; }
        Vector2 m = mouse.position.ReadValue();
        Vector2 c = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 d = m - c;
        if (d.magnitude < 45f) return; // дедзона у центра — держим текущий выбор
        float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; if (ang < 0f) ang += 360f;
        int sector = Mathf.FloorToInt(((ang + 45f) % 360f) / 90f); // 0=В,1=С,2=З,3=Ю
        if (sector < n) hoveredSlot = sector;
    }

    void OnGUI()
    {
        if (!wheelOpen) return;
        int n = Mathf.Min(4, loadout != null ? loadout.SlotCount : 0);
        float cx = Screen.width / 2f, cy = Screen.height / 2f, R = 135f;
        var prev = GUI.color;

        GUI.color = new Color(0f, 0f, 0f, 0.45f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        var center = new GUIStyle(GUI.skin.label) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        center.normal.textColor = Color.white;
        GUI.Label(new Rect(cx - 170f, cy - 12f, 340f, 24f), "Доп. спел (ПКМ) — отпусти Alt", center);

        Vector2[] pos =
        {
            new Vector2(cx + R, cy),   // 0 В (право)
            new Vector2(cx, cy - R),   // 1 С (верх)
            new Vector2(cx - R, cy),   // 2 З (лево)
            new Vector2(cx, cy + R),   // 3 Ю (низ)
        };
        for (int i = 0; i < n; i++)
        {
            var s = loadout.Slot(i);
            string nm = (s != null && s.nodes.Count > 0) ? s.name : "— пусто —";
            bool hov = i == hoveredSlot;
            bool sel = i == selectedSlot;
            var rect = new Rect(pos[i].x - 92f, pos[i].y - 27f, 184f, 54f);
            GUI.color = hov ? new Color(0.95f, 0.8f, 0.2f, 0.97f) : new Color(0.1f, 0.12f, 0.16f, 0.92f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var st = new GUIStyle(GUI.skin.label)
            { fontSize = 14, alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = hov ? FontStyle.Bold : FontStyle.Normal };
            st.normal.textColor = hov ? Color.black : Color.white;
            GUI.Label(rect, (sel ? "✓ " : "") + (i + 1) + ". " + nm, st);
        }
        GUI.color = prev;
    }

    void TryCast(ScriptModel script, bool redirect)
    {
        if (script == null || script.nodes.Count == 0) { LastCast = "— слот пуст —"; return; }
        if (!script.IsValid(throughput))
        {
            LastCast = $"«{script.name}»: " + SpellText.Validity(script, throughput);
            return;
        }

        cooldown = globalCooldown;

        float tierMul = instability != null ? instability.CostMultiplier : 1f;
        float cost = script.ComputeCost() * tierMul;
        SinkAllocation sink = redirect ? SinkAllocation.ToEnvironment : script.sink;

        var source = SpellParser.Source(script);
        var segs = SpellParser.Parse(script);
        if (segs.Count == 0) { LastCast = "— нет формы —"; return; }

        // Разбираем под-сегменты по типу триггера.
        var onhit = new List<SpellSegment>();
        var after = new List<SpellSegment>();
        var ondeath = new List<SpellSegment>();
        for (int i = 1; i < segs.Count; i++)
        {
            var t = segs[i].trigger;
            if (t == null) continue;
            if (t.id == "log_onhit") onhit.Add(segs[i]);
            else if (t.id == "log_after") after.Add(segs[i]);
            else if (t.id == "log_ondeath") ondeath.Add(segs[i]);
        }

        Vector3 aim = AimPoint();
        Vector3 origin = Elevate(transform.position);
        Vector3 dir = Flat(aim - origin, transform.forward);

        FireSegment(segs[0], source, aim, origin, dir, tierMul, onhit, ondeath);
        foreach (var sub in after)
            StartCoroutine(FireAfterCo(afterDelay, sub, source, aim, tierMul));

        float n = ApplySink(script, cost, aim, sink);
        LastCast = $"Каст «{script.name}»: Э{cost:0.#}{(redirect ? " →среда" : "")}, Н+{n:0}";
    }

    // === Выпуск одного сегмента ===
    void FireSegment(SpellSegment seg, NodeSO source, Vector3 aim, Vector3 origin, Vector3 dir,
                     float tierMul, List<SpellSegment> onhitSubs, List<SpellSegment> ondeathSubs)
    {
        float segCost = SegCost(seg, tierMul);
        var payload = BuildPayload(seg, segCost);
        Color col = DomainColor(source);

        int splitN = Has(seg, "mod_split") ? 3 : 1;
        int echo = Has(seg, "mod_echo") ? 2 : 1;
        bool focus = Has(seg, "mod_focus");
        float pSpeed = focus ? projectileSpeed * 1.5f : projectileSpeed;

        // Действие при попадании: породить под-формы + трансмутировать точку.
        System.Action<Vector3> onHit = null;
        bool needHit = (onhitSubs != null && onhitSubs.Count > 0) || payload.transmute;
        if (needHit)
            onHit = pt =>
            {
                if (onhitSubs != null)
                    foreach (var sub in onhitSubs)
                        FireSegment(sub, source, pt, Elevate(pt), dir, tierMul, null, null);
                if (payload.transmute && environment != null) environment.Transmute(pt);
            };

        string fid = seg.form != null ? seg.form.id : "form_projectile";
        for (int e = 0; e < echo; e++)
        {
            switch (fid)
            {
                case "form_self":
                    DoSelf(seg, source, payload, onHit);
                    break;
                case "form_wave":
                    DoWave(aim, payload, col, onHit);
                    break;
                case "form_beam":
                    DoBeam(origin + dir * 0.6f, dir, payload, col, splitN, focus, onHit);
                    break;
                case "form_rune":
                    Rune.Spawn(aim, 2.5f, payload, afterDelay * (Has(seg, "log_after") ? 1f : 0f), Team.Player, col);
                    if (payload.transmute && environment != null) environment.Transmute(aim);
                    break;
                case "form_shield":
                    float dur = Mathf.Clamp(3f + segCost * 0.3f, 3f, 8f);
                    if (seg.trigger == null) Shield.Spawn(transform, 2.8f, dur, payload, Team.Player, col); // первичный — на игроке
                    else Shield.SpawnAt(aim, 2.8f, dur, payload, Team.Player, col);                        // под-форма — в точке события
                    break;
                case "form_drone":
                    Drone.Spawn(aim, payload, Team.Player, col, pSpeed);
                    break;
                case "form_bind":
                    DoBind(origin, dir, payload, col, pSpeed, source, dir, tierMul, ondeathSubs);
                    break;
                default:
                    SpawnProjectiles(origin, dir, payload, col, splitN, pSpeed, onHit);
                    break;
            }
        }
    }

    IEnumerator FireAfterCo(float delay, SpellSegment seg, NodeSO source, Vector3 aim, float tierMul)
    {
        yield return new WaitForSeconds(delay);
        FireSegment(seg, source, aim, Elevate(aim), transform.forward, tierMul, null, null);
    }

    // === Доставка форм ===

    void SpawnProjectiles(Vector3 origin, Vector3 dir, SpellPayload payload, Color col, int count, float pSpeed, System.Action<Vector3> onHit)
    {
        if (count < 1) count = 1;
        if (count > 1) payload.damage /= count;
        const float spread = 20f;
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0f : i / (float)(count - 1) - 0.5f;
            Vector3 d = Quaternion.Euler(0f, t * spread, 0f) * dir;
            Projectile.Spawn(origin + d * 0.8f, d, pSpeed, 3f, payload, Team.Player, col, onHit);
        }
    }

    void DoBeam(Vector3 origin, Vector3 dir, SpellPayload payload, Color col, int count, bool focus, System.Action<Vector3> onHit)
    {
        if (count < 1) count = 1;
        if (count > 1) payload.damage /= count;
        float range = focus ? 22f : 16f;
        const float spread = 16f;
        for (int b = 0; b < count; b++)
        {
            float t = count == 1 ? 0f : b / (float)(count - 1) - 0.5f;
            Vector3 d = Quaternion.Euler(0f, t * spread, 0f) * dir;
            payload.PrevPos = origin;
            bool hitAny = false;
            foreach (var hit in Physics.RaycastAll(origin, d, range))
            {
                var h = hit.collider.GetComponentInParent<Health>();
                if (h != null && h.team != Team.Player && !h.IsDead)
                {
                    h.TakeDamage(payload.damage);
                    payload.ApplyStatus(h.gameObject);
                    if (!hitAny && onHit != null) { onHit(hit.point); hitAny = true; }
                }
            }
            if (!hitAny && onHit != null) onHit(origin + d * range);
            VfxBeam(origin, d, range, col);
        }
    }

    void DoWave(Vector3 center, SpellPayload payload, Color col, System.Action<Vector3> onHit)
    {
        payload.PrevPos = center;
        foreach (var c in Physics.OverlapSphere(center, waveRadius))
        {
            var h = c.GetComponentInParent<Health>();
            if (h != null && h.team != Team.Player && !h.IsDead)
            {
                h.TakeDamage(payload.damage);
                payload.ApplyStatus(h.gameObject);
            }
        }
        VfxRing(center, waveRadius, col);
        onHit?.Invoke(center);
    }

    // Форма «На себя»: все эффекты сегмента применяются к кастеру / вокруг него.
    void DoSelf(SpellSegment seg, NodeSO source, SpellPayload payload, System.Action<Vector3> onHit)
    {
        if (payload.heal > 0f && health != null) health.Heal(payload.heal);
        if (HasEffect(seg, "eff_accelerate")) { var pc = GetComponent<PlayerController>(); if (pc != null) pc.AddHaste(1.6f, 4f); }
        if (HasEffect(seg, "eff_reveal")) { var st = GetComponent<StealthSystem>(); if (st != null) st.Hide(5f); } // Скрыть = невидимость
        if (payload.knockback > 0f) SelfNova(payload, true);
        if (payload.freeze) SelfNova(payload, false);
        if (payload.transmute && environment != null) environment.Transmute(transform.position);
        VfxRing(transform.position, selfNovaRadius, DomainColor(source));
        onHit?.Invoke(transform.position);
    }

    void SelfNova(SpellPayload payload, bool push)
    {
        payload.PrevPos = transform.position;
        foreach (var c in Physics.OverlapSphere(transform.position, selfNovaRadius))
        {
            var h = c.GetComponentInParent<Health>();
            if (h == null || h.team == Team.Player || h.IsDead) continue;
            if (push)
            {
                var en = h.GetComponentInParent<Enemy>();
                if (en != null) en.Knockback(h.transform.position - transform.position, payload.knockback > 0f ? payload.knockback : 4f);
            }
            else payload.ApplyStatus(h.gameObject);
        }
    }

    // Привязка: снаряд-носитель вешает DoT; при ondeath-субах подписывается на смерть цели.
    void DoBind(Vector3 origin, Vector3 dir, SpellPayload payload, Color col, float pSpeed,
                NodeSO source, Vector3 segDir, float tierMul, List<SpellSegment> ondeathSubs)
    {
        payload.dot = Mathf.Max(payload.dot, Mathf.Max(2f, payload.damage * 0.4f));
        payload.dotDuration = 4f;

        System.Action<Vector3> onHit = pt =>
        {
            if (ondeathSubs == null || ondeathSubs.Count == 0) return;
            var h = NearestEnemyAt(pt, 1.6f);
            if (h == null) return;
            System.Action<Health> handler = null;
            handler = dead =>
            {
                h.OnDeath -= handler;
                foreach (var sub in ondeathSubs)
                    FireSegment(sub, source, dead.transform.position, Elevate(dead.transform.position), segDir, tierMul, null, null);
            };
            h.OnDeath += handler;
        };
        Projectile.Spawn(origin + dir * 0.8f, dir, pSpeed, 3f, payload, Team.Player, col, onHit);
    }

    // Возвращает добавленную Нестабильность (для HUD). Экономика — по всему скрипту.
    float ApplySink(ScriptModel s, float cost, Vector3 aim, SinkAllocation sink)
    {
        NodeSO source = First(s, NodeCategory.Source);
        float reservoirFree = environment != null ? environment.ReservoirDiscount(source, transform.position) : 0f;

        if (sink.self > 0f && health != null) health.TakeDamage(cost * sink.self);
        if (sink.environment > 0f && environment != null) environment.SpawnSinkEffect(source, aim, cost * sink.environment);
        if (sink.debt > 0f && environment != null) environment.AddDistortion(aim, cost * sink.debt);

        float nonFreeFrac = Mathf.Clamp01(sink.NonFreeFraction - reservoirFree);
        float n = Mathf.Round(cost * nonFreeFrac / 4f * TempoMul(s));
        if (instability != null) instability.Add(n);
        return n;
    }

    // === Сборка нагрузки из стека эффектов сегмента ===
    SpellPayload BuildPayload(SpellSegment seg, float cost)
    {
        var p = new SpellPayload();
        if (seg.effects.Count == 0) { p.damage = cost; return p; }

        float em = EffectMul(seg.mods);
        float sumBase = 0f;
        foreach (var e in seg.effects) sumBase += Mathf.Max(1, e.baseEnergy);

        foreach (var e in seg.effects)
        {
            float share = cost * (Mathf.Max(1, e.baseEnergy) / Mathf.Max(1f, sumBase));
            switch (e.id)
            {
                case "eff_accelerate": p.damage += share * em; break;
                case "eff_freeze": p.freeze = true; p.slowFactor = 0.4f; p.slowDuration = 3f; p.damage += share * 0.4f * em; break;
                case "eff_push": p.knockback += share * em; p.damage += share * 0.3f * em; break;
                case "eff_heal": p.heal += share * em; p.damage += share * em; break;
                case "eff_reveal": p.reveal = true; break;
                case "eff_dispel": p.dispel = true; p.damage += share * 0.5f * em; break;
                case "eff_transmute": p.transmute = true; p.damage += share * 0.5f * em; break;
                default: p.damage += share * em; break;
            }
        }
        if (Has(seg, "mod_chain")) { p.chain = 2; p.chainRange = 5f; }
        return p;
    }

    float SegCost(SpellSegment seg, float tierMul)
    {
        float baseE = 0f;
        foreach (var e in seg.effects) baseE += e.baseEnergy;
        float mul = 1f;
        foreach (var m in seg.mods) if (m != null && m.costMul > 0f) mul *= m.costMul;
        if (Has(seg, "mod_chain")) mul *= 1.5f;
        return baseE * mul * tierMul;
    }

    static float EffectMul(List<NodeSO> mods)
    {
        float m = 1f;
        foreach (var n in mods) if (n != null && n.effectMul > 0f) m *= n.effectMul;
        return m;
    }

    static bool Has(SpellSegment seg, string id)
    {
        foreach (var n in seg.mods) if (n != null && n.id == id) return true;
        foreach (var n in seg.conds) if (n != null && n.id == id) return true;
        return false;
    }

    static bool HasEffect(SpellSegment seg, string id)
    {
        foreach (var n in seg.effects) if (n != null && n.id == id) return true;
        return false;
    }

    Health NearestEnemyAt(Vector3 pt, float radius)
    {
        Health best = null; float bestSqr = radius * radius;
        foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
        {
            if (h == null || h.IsDead || h.team == Team.Player) continue;
            float sqr = (h.transform.position - pt).sqrMagnitude;
            if (sqr <= bestSqr) { bestSqr = sqr; best = h; }
        }
        return best;
    }

    Vector3 AimPoint()
    {
        var mouse = Mouse.current;
        if (cam == null) cam = Camera.main;
        if (cam != null && mouse != null)
        {
            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane ground = new Plane(Vector3.up, new Vector3(0f, castHeight, 0f));
            if (ground.Raycast(ray, out float d)) return ray.GetPoint(d);
        }
        return transform.position + transform.forward * 4f;
    }

    Vector3 Elevate(Vector3 p) => new Vector3(p.x, castHeight, p.z);

    static Vector3 Flat(Vector3 v, Vector3 fallback)
    {
        v.y = 0f;
        if (v.sqrMagnitude < 0.0001f) { fallback.y = 0f; return fallback.normalized; }
        return v.normalized;
    }

    static NodeSO First(ScriptModel s, NodeCategory cat)
    {
        foreach (var n in s.nodes) if (n != null && n.category == cat) return n;
        return null;
    }

    static float TempoMul(ScriptModel s)
    {
        float m = 1f;
        foreach (var n in s.nodes)
            if (n != null && n.category == NodeCategory.Modifier && n.instabilityMul > 0f) m *= n.instabilityMul;
        return m;
    }

    static Color DomainColor(NodeSO source)
    {
        if (source == null) return Color.white;
        switch (source.id)
        {
            case "src_thermo": return new Color(0.5f, 0.85f, 1f);
            case "src_kinetic": return new Color(0.9f, 0.9f, 0.9f);
            case "src_entropy": return new Color(0.6f, 0.4f, 0.7f);
            case "src_chrono": return new Color(0.9f, 0.5f, 1f);
            case "src_bio": return new Color(0.5f, 0.9f, 0.4f);
            case "src_signal": return new Color(1f, 0.9f, 0.3f);
            default: return Color.white;
        }
    }

    void VfxRing(Vector3 center, float radius, Color col)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "WaveVfx";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = center;
        go.transform.localScale = new Vector3(radius * 2f, 0.05f, radius * 2f);
        go.GetComponent<Renderer>().material.color = new Color(col.r, col.g, col.b, 0.5f);
        Destroy(go, 0.3f);
    }

    void VfxBeam(Vector3 origin, Vector3 dir, float length, Color col)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "BeamVfx";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = origin + dir * (length * 0.5f);
        go.transform.up = dir;
        go.transform.localScale = new Vector3(0.15f, length * 0.5f, 0.15f);
        go.GetComponent<Renderer>().material.color = col;
        Destroy(go, 0.12f);
    }
}
