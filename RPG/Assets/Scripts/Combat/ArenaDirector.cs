using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Режиссёр арены (Фаза 5): строит обстановку (резервуар-поток, узкое место, опасная зона),
// спавнит смешанную волну архетипов, давящих на позицию, и держит условия победы/поражения.
// Победа — все враги мертвы; поражение — игрок мёртв. R перезапускает сцену.
public class ArenaDirector : MonoBehaviour
{
    [Header("Состав волны")]
    public int swarm = 3;
    public bool spawnPusher = true;
    public bool spawnZoner = true;
    public bool spawnAnchor = true;
    public float ringRadius = 13f;

    [Header("Обстановка")]
    public bool buildProps = true;

    readonly List<Health> enemies = new List<Health>();
    Health player;
    int state; // 0 — идёт бой, 1 — победа, 2 — поражение

    void Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) player = pc.GetComponent<Health>();

        if (buildProps) BuildProps();
        TextureGround();
        SpawnWave();
    }

    // Текстура земли на большой пол (тайлинг, чтобы карта повторялась, а не растягивалась).
    void TextureGround()
    {
        if (Surfaces.Ground == null) return;
        var go = GameObject.Find("Ground");
        if (go == null) return;
        var r = go.GetComponent<Renderer>();
        if (r == null) return;
        var m = new Material(Surfaces.Ground);
        m.mainTextureScale = new Vector2(12f, 12f);
        r.material = m;
    }

    // ── Обстановка ───────────────────────────────────────────────────────────
    void BuildProps()
    {
        // Узкое место: две стены с проходом по центру — заставляет выбирать линию.
        Wall(new Vector3(-3.5f, 1f, 6f), new Vector3(5f, 2f, 0.6f));
        Wall(new Vector3( 4.5f, 1f, 6f), new Vector3(5f, 2f, 0.6f));

        // Поток (Кинетика) — второй резервуар-выгода, синий диск.
        var pool = new GameObject("Поток");
        pool.transform.position = new Vector3(-9f, 0.05f, -6f);
        var rv = pool.AddComponent<Reservoir>();
        rv.domainSourceId = "src_kinetic"; rv.radius = 4f; rv.discount = 0.8f;
        Disc(pool.transform, 8f, new Color(0.3f, 0.55f, 0.95f));

        // Опасный разлом — вечная зона, жалит того, кто в ней стоит (владелец Enemy → бьёт игрока).
        Hazard.Spawn(new Vector3(8f, 0f, -7f), 3f, 6f, 0f,
                     new Color(0.85f, 0.25f, 0.2f), Team.Enemy);
    }

    void Wall(Vector3 pos, Vector3 size)
    {
        var w = GameObject.CreatePrimitive(PrimitiveType.Cube);
        w.name = "Стена";
        w.transform.position = pos;
        w.transform.localScale = size;
        w.GetComponent<Renderer>().material.color = new Color(0.35f, 0.35f, 0.4f);
    }

    void Disc(Transform parent, float diameter, Color col)
    {
        var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        d.name = "Визуал"; Destroy(d.GetComponent<Collider>());
        d.transform.SetParent(parent, false);
        d.transform.localPosition = Vector3.zero;
        d.transform.localScale = new Vector3(diameter, 0.02f, diameter);
        d.GetComponent<Renderer>().material.color = col;
    }

    // ── Волна ────────────────────────────────────────────────────────────────
    void SpawnWave()
    {
        var slots = new List<float>();
        int total = swarm + (spawnPusher ? 1 : 0) + (spawnZoner ? 1 : 0);
        for (int i = 0; i < total; i++) slots.Add((360f / Mathf.Max(1, total)) * i);
        int s = 0;

        for (int i = 0; i < swarm; i++)
            SpawnAt(RingPos(slots[s++]), EnemyArchetype.Swarm);
        if (spawnPusher) SpawnAt(RingPos(slots[s++]), EnemyArchetype.Pusher);
        if (spawnZoner)  SpawnAt(RingPos(slots[s++]), EnemyArchetype.Zoner);

        // Якорь — на Костре (Термо-резервуар): глушит его, пока жив. Так контестится
        // самый ходовой резервуар у центра — есть смысл его «отбивать».
        if (spawnAnchor)
        {
            Vector3 anchorPos = new Vector3(0f, 1f, -ringRadius);
            var rv = PickReservoir("src_thermo");
            if (rv != null) anchorPos = rv.transform.position + new Vector3(0f, 1f, 0f);
            SpawnAt(anchorPos, EnemyArchetype.Anchor);
        }
    }

    // Резервуар нужного домена (иначе — любой первый).
    Reservoir PickReservoir(string domainId)
    {
        Reservoir any = null;
        foreach (var rv in FindObjectsByType<Reservoir>(FindObjectsSortMode.None))
        {
            if (any == null) any = rv;
            if (rv.domainSourceId == domainId) return rv;
        }
        return any;
    }

    Vector3 RingPos(float angDeg)
    {
        float a = angDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ringRadius + Vector3.up;
    }

    void SpawnAt(Vector3 pos, EnemyArchetype arch)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Враг·" + arch;
        go.transform.position = pos;
        Destroy(go.GetComponent<CapsuleCollider>());
        go.AddComponent<CharacterController>();

        float hp; float spd; float scale; Color col;
        switch (arch)
        {
            case EnemyArchetype.Swarm:  hp = 18; spd = 5.0f; scale = 0.7f; col = new Color(0.7f, 0.5f, 0.85f); break;
            case EnemyArchetype.Pusher: hp = 55; spd = 3.6f; scale = 1.3f; col = new Color(0.9f, 0.45f, 0.3f); break;
            case EnemyArchetype.Zoner:  hp = 34; spd = 3.0f; scale = 1.0f; col = new Color(0.5f, 0.8f, 0.4f); break;
            case EnemyArchetype.Anchor: hp = 85; spd = 1.6f; scale = 1.4f; col = new Color(0.55f, 0.25f, 0.25f); break;
            default:                    hp = 40; spd = 3.0f; scale = 1.0f; col = new Color(0.55f, 0.3f, 0.75f); break;
        }
        go.transform.localScale = Vector3.one * scale;
        go.GetComponent<Renderer>().material.color = col;

        var h = go.AddComponent<Health>();
        h.team = Team.Enemy; h.maxHP = hp; h.currentHP = hp; h.respawn = false;

        go.AddComponent<StatusReceiver>();
        go.AddComponent<SurfaceAgent>();
        var en = go.AddComponent<Enemy>();
        en.archetype = arch; en.speed = spd;

        enemies.Add(h);
    }

    // ── Победа / поражение ──────────────────────────────────────────────────
    void Update()
    {
        if (GameMode.WorkbenchOpen) return;

        if (state == 0)
        {
            if (player != null && player.IsDead) EndGame(2);
            else if (AllDead()) EndGame(1);
        }
        else
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }
    }

    bool AllDead()
    {
        foreach (var h in enemies) if (h != null && !h.IsDead) return false;
        return enemies.Count > 0;
    }

    void EndGame(int result)
    {
        state = result;
        Time.timeScale = 0f; // замораживаем всё; OnGUI и Update (R) работают и так
    }

    // Страховка от «застрявшей» паузы при выходе из Play с экраном победы/поражения.
    void OnDisable()
    {
        if (state != 0) Time.timeScale = 1f;
    }

    void OnGUI()
    {
        if (state == 0) return;
        var prev = GUI.color;
        var box = new Rect(Screen.width * 0.5f - 200f, Screen.height * 0.4f, 400f, 120f);
        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(box, Texture2D.whiteTexture);
        GUI.color = Color.white;

        var title = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        var hint = new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = state == 1 ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.5f, 0.45f);
        hint.normal.textColor = Color.white;

        GUI.Label(new Rect(box.x, box.y + 20f, box.width, 50f),
                  state == 1 ? "ПОБЕДА" : "ПОРАЖЕНИЕ", title);
        GUI.Label(new Rect(box.x, box.y + 72f, box.width, 30f),
                  "R — заново", hint);
        GUI.color = prev;
    }
}
