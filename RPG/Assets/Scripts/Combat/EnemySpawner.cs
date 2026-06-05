using UnityEngine;

// Спавнит несколько врагов кольцом вокруг центра при старте. Враги строятся в коде
// (капсула + CharacterController + Enemy/Health/StatusReceiver/SurfaceAgent). Числа — в инспекторе.
public class EnemySpawner : MonoBehaviour
{
    [Header("Враги")]
    public int count = 5;
    public float enemyHP = 40f;
    public float enemySpeed = 3f;
    public bool respawn = true;
    public float respawnDelay = 3f;
    public int enchantedCount = 1; // сколько врагов с чарами (×0.5 урона) — мишень для Диспела

    [Header("Размещение")]
    public float radius = 12f;        // радиус кольца спавна вокруг центра
    public Vector3 center = Vector3.zero;
    public Color color = new Color(0.55f, 0.3f, 0.75f);

    void Start()
    {
        for (int i = 0; i < count; i++)
        {
            float ang = (360f / Mathf.Max(1, count)) * i * Mathf.Deg2Rad;
            Vector3 pos = center + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * radius;
            pos.y = 1f;
            SpawnOne(pos, i);
        }
    }

    void SpawnOne(Vector3 pos, int idx)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = "Враг " + (idx + 1);
        go.transform.position = pos;

        // Капсула-примитив идёт с CapsuleCollider — меняем на CharacterController.
        Destroy(go.GetComponent<CapsuleCollider>());
        go.AddComponent<CharacterController>(); // дефолт height2/radius0.5/center0 — ок

        go.GetComponent<Renderer>().material.color = color;

        var hp = go.AddComponent<Health>();
        hp.team = Team.Enemy;
        hp.maxHP = enemyHP;
        hp.currentHP = enemyHP;        // Awake уже отработал со старым значением — выставляем явно
        hp.respawn = respawn;
        hp.respawnDelay = respawnDelay;

        go.AddComponent<StatusReceiver>();
        go.AddComponent<SurfaceAgent>();
        var en = go.AddComponent<Enemy>();
        en.speed = enemySpeed;

        // Первые enchantedCount врагов получают чары (×0.5 урона) — цель для Диспела.
        if (idx < enchantedCount)
        {
            go.AddComponent<Enchantment>();
            go.GetComponent<Renderer>().material.color = color * 1.6f; // ярче — «зачарован»
        }
    }
}
