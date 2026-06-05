using UnityEngine;

// Архетипы врага (Фаза 5) — все давят на ОСЬ ПОЗИЦИИ, каждый по-своему:
//   Chaser  — простой преследователь (база).
//   Swarm   — рой-мелочь: быстрый, хлипкий; та же логика, что Chaser, отличается числами.
//   Pusher  — Вытеснитель: подбегает и ТОЛКАЕТ игрока, отнимая выгодную позицию.
//   Zoner   — Зонёр: держит дистанцию и засевает землю под игроком зонами распада.
//   Anchor  — Якорь: сидит на резервуаре (глушит его скидку) и долбит издали снарядами.
public enum EnemyArchetype { Chaser, Swarm, Pusher, Zoner, Anchor }

// Базовый враг-преследователь + архетипы. Идёт к игроку, замедляется статусом (Заморозка),
// принимает отбрасывание и скользит по льду (SurfaceAgent) — ось «среда».
[RequireComponent(typeof(CharacterController))]
public class Enemy : MonoBehaviour
{
    public EnemyArchetype archetype = EnemyArchetype.Chaser;
    public float speed = 3f;
    public float stopDistance = 1.6f;
    public float gravity = -20f;

    [Header("Отбрасывание (толчок)")]
    public float knockbackScale = 4f;     // импульс = сила толчка × это
    public float knockbackDamping = 4f;   // как быстро гаснет (меньше = дальше летит)
    public float controlLockTime = 0.4f;  // пока летит — не преследует (не «держит курс»)

    [Header("Сцепление (среда)")]
    public float accelGround = 30f;
    public float accelIce = 5f;

    [Header("Вытеснитель")]
    public float pushReach = 2.4f;        // на какой дистанции толкает игрока
    public float pushForce = 11f;         // сила толчка по игроку
    public float pushDamage = 4f;         // лёгкий урон при толчке
    public float pushCooldown = 1.6f;

    [Header("Зонёр")]
    public float preferredDist = 7f;      // комфортная дистанция кайта
    public float lobCooldown = 3f;        // как часто сеет зону под игроком
    public float lobRadius = 2.6f;
    public float lobDps = 5f;
    public float lobLife = 5f;

    [Header("Якорь")]
    public float anchorLeash = 3f;        // насколько отходит от точки якоря
    public float shootCooldown = 2f;
    public float shootDamage = 6f;
    public float shootSpeed = 11f;
    public float reservoirBlockRange = 5f; // глушит резервуар в этом радиусе

    CharacterController cc;
    StatusReceiver status;
    SurfaceAgent surface;
    Health health;
    Transform target;
    PlayerController targetCtrl;
    StealthSystem targetStealth;
    Reservoir blocked;            // резервуар, который глушит Якорь
    Vector3 anchorPos;

    float verticalVel;
    Vector3 knockbackVel;
    Vector3 horizontalVel;
    float controlLock;
    float abilityTimer;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        status = GetComponent<StatusReceiver>();
        surface = GetComponent<SurfaceAgent>();
        health = GetComponent<Health>();
        anchorPos = transform.position;
    }

    void Start()
    {
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null)
        {
            target = pc.transform;
            targetCtrl = pc;
            targetStealth = pc.GetComponent<StealthSystem>();
        }
        if (archetype == EnemyArchetype.Anchor) ClaimReservoir();
        if (health != null) health.OnDeath += OnDied;
        abilityTimer = Random.Range(0.3f, 1.2f); // разброс, чтобы не били синхронно
    }

    void OnDestroy()
    {
        if (health != null) health.OnDeath -= OnDied;
        ReleaseReservoir();
    }

    void OnDied(Health h)
    {
        ReleaseReservoir(); // мёртвый Якорь больше не глушит резервуар
    }

    void Update()
    {
        if (GameMode.WorkbenchOpen) return;
        if (health != null && health.IsDead) return; // мёртвый не двигается и не бьёт

        controlLock -= Time.deltaTime;
        abilityTimer -= Time.deltaTime;
        bool pushed = controlLock > 0f; // во время толчка преследование отключено
        bool hidden = targetStealth != null && targetStealth.Hidden; // «Скрыть» — теряем цель
        bool canSeeTarget = target != null && !hidden;

        Vector3 desired = Vector3.zero;
        if (canSeeTarget && !pushed)
            desired = DesiredVelocity();

        // Поворот к игроку (если видим).
        if (canSeeTarget)
        {
            Vector3 look = target.position - transform.position; look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(look), 8f * Time.deltaTime);
        }

        // Способности архетипа (на своём кулдауне).
        if (canSeeTarget && !pushed && abilityTimer <= 0f)
            TryAbility();

        // Инерция с учётом сцепления: на льду преследователь проскакивает мимо.
        bool onIce = surface != null && surface.OnIce;
        float accel = onIce ? accelIce : accelGround;
        horizontalVel = Vector3.MoveTowards(horizontalVel, desired, accel * Time.deltaTime);

        Vector3 horizontal = horizontalVel + knockbackVel;
        knockbackVel = Vector3.Lerp(knockbackVel, Vector3.zero, knockbackDamping * Time.deltaTime);

        if (cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
        verticalVel += gravity * Time.deltaTime;

        cc.Move((horizontal + Vector3.up * verticalVel) * Time.deltaTime);
    }

    // Куда хочет двигаться архетип в этот кадр.
    Vector3 DesiredVelocity()
    {
        float spd = speed * (status != null ? status.SpeedMultiplier : 1f);
        Vector3 to = target.position - transform.position; to.y = 0f;
        float dist = to.magnitude;
        Vector3 dir = dist > 0.001f ? to / dist : Vector3.zero;

        switch (archetype)
        {
            case EnemyArchetype.Zoner:
            {
                // Кайт: держим preferredDist — близко отступаем, далеко подходим.
                if (dist < preferredDist * 0.8f) return -dir * spd;           // отступаем
                if (dist > preferredDist * 1.25f) return dir * spd;           // подходим
                // в «коридоре» — боковой стрейф, чтобы не стоять столбом
                return new Vector3(-dir.z, 0f, dir.x) * spd * 0.6f;
            }
            case EnemyArchetype.Anchor:
            {
                // Держится точки якоря; если оттолкнули — возвращается.
                Vector3 toAnchor = anchorPos - transform.position; toAnchor.y = 0f;
                if (toAnchor.magnitude > anchorLeash) return toAnchor.normalized * spd;
                return Vector3.zero; // на месте — он стрелок
            }
            case EnemyArchetype.Pusher:
            {
                // Прёт вплотную, чтобы вытолкнуть; у самого тела чуть тормозит.
                if (dist > pushReach * 0.7f) return dir * spd;
                return Vector3.zero;
            }
            default: // Chaser / Swarm
            {
                if (dist > stopDistance) return dir * spd;
                return Vector3.zero;
            }
        }
    }

    // Спецспособность архетипа.
    void TryAbility()
    {
        Vector3 to = target.position - transform.position; to.y = 0f;
        float dist = to.magnitude;

        switch (archetype)
        {
            case EnemyArchetype.Pusher:
                if (dist <= pushReach && targetCtrl != null)
                {
                    Vector3 away = to.sqrMagnitude > 0.0001f ? to.normalized : transform.forward;
                    targetCtrl.Knockback(away, pushForce);
                    var ph = targetCtrl.GetComponent<Health>();
                    if (ph != null) ph.TakeDamage(pushDamage);
                    knockbackVel = -away * 2f;          // лёгкая отдача назад
                    controlLock = 0.5f;                  // короткая пауза после толчка
                    abilityTimer = pushCooldown;
                }
                break;

            case EnemyArchetype.Zoner:
                // Сеем зону под текущей позицией игрока — «не стой тут».
                DecayPatchVsPlayer(target.position);
                abilityTimer = lobCooldown;
                break;

            case EnemyArchetype.Anchor:
            {
                Vector3 muzzle = transform.position + transform.forward * 0.8f + Vector3.up * 0.2f;
                Vector3 shotDir = (target.position + Vector3.up * 0.5f) - muzzle;
                var payload = new SpellPayload { damage = shootDamage };
                Projectile.Spawn(muzzle, shotDir, shootSpeed, 4f, payload, Team.Enemy,
                                 new Color(0.95f, 0.4f, 0.2f));
                abilityTimer = shootCooldown;
                break;
            }
        }
    }

    // Зона Зонёра, опасная и для игрока (бьёт по HP того, кто стоит внутри).
    void DecayPatchVsPlayer(Vector3 pos)
    {
        Hazard.Spawn(pos, lobRadius, lobDps, lobLife,
                     new Color(0.6f, 0.85f, 0.3f), Team.Enemy);
    }

    void ClaimReservoir()
    {
        Reservoir best = null; float bestSqr = reservoirBlockRange * reservoirBlockRange;
        foreach (var rv in FindObjectsByType<Reservoir>(FindObjectsSortMode.None))
        {
            float sqr = (rv.transform.position - transform.position).sqrMagnitude;
            if (sqr <= bestSqr) { bestSqr = sqr; best = rv; }
        }
        if (best != null) { best.Blocked = true; blocked = best; }
    }

    void ReleaseReservoir()
    {
        if (blocked != null) { blocked.Blocked = false; blocked = null; }
    }

    public void Knockback(Vector3 dir, float force)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        knockbackVel = dir.normalized * force * knockbackScale; // чистый импульс отлёта
        horizontalVel = Vector3.zero;                            // гасим инерцию преследования
        controlLock = controlLockTime;                           // на время толчка не «держит курс»
    }
}
