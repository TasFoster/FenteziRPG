using UnityEngine;
using UnityEngine.InputSystem;

// Управление игроком для изо-прототипа «ИСТОК».
// Камеро-относительное движение по плоскости XZ + рывок-уклонение (Space).
// Использует новый Input System (в проекте activeInputHandler = 1).
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Движение")]
    public float moveSpeed = 6f;
    public float rotationSpeed = 15f;
    public float gravity = -20f;

    [Header("Сцепление (среда)")]
    public float accelGround = 60f; // почти мгновенный контроль на твёрдой земле
    public float accelIce = 7f;     // на льду — скользко, скорость меняется медленно

    [Header("Рывок (уклонение)")]
    public float dodgeSpeed = 18f;
    public float dodgeDuration = 0.18f;
    public float dodgeCooldown = 0.6f;

    CharacterController cc;
    Camera cam;
    InstabilitySystem instability;
    SurfaceAgent surface;
    float verticalVel;
    float dodgeTimer;
    float cooldownTimer;
    Vector3 dodgeDir;
    Vector3 lastMoveDir = Vector3.forward;
    Vector3 horizontalVel;
    float hasteMult = 1f;
    float hasteTimer;
    Vector3 knockbackVel;          // внешний импульс (толчок Вытеснителя, взрыв)
    float knockbackDamping = 5f;
    float controlLock;             // пока летим — управление отключено

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        cam = Camera.main;
        instability = GetComponent<InstabilitySystem>();
        surface = GetComponent<SurfaceAgent>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (GameMode.WorkbenchOpen) return;                       // заморозка в верстаке
        if (instability != null && instability.IsStunned) return; // оглушение при Срыве

        if (hasteTimer > 0f) { hasteTimer -= Time.deltaTime; if (hasteTimer <= 0f) hasteMult = 1f; }
        controlLock -= Time.deltaTime;

        // Камеро-относительные оси, спроецированные на землю (XZ).
        Vector3 camF = Vector3.forward, camR = Vector3.right;
        if (cam != null)
        {
            camF = cam.transform.forward; camF.y = 0f; camF.Normalize();
            camR = cam.transform.right;   camR.y = 0f; camR.Normalize();
        }

        float h = (kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f);
        float v = (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f);
        Vector3 input = camF * v + camR * h;
        if (input.sqrMagnitude > 1f) input.Normalize();
        if (input.sqrMagnitude > 0.01f) lastMoveDir = input;
        if (controlLock > 0f) input = Vector3.zero; // пока отброшены — рулить нельзя (но рывок спасает)

        // Старт рывка.
        cooldownTimer -= Time.deltaTime;
        if (kb.spaceKey.wasPressedThisFrame && dodgeTimer <= 0f && cooldownTimer <= 0f)
        {
            dodgeTimer = dodgeDuration;
            cooldownTimer = dodgeCooldown;
            dodgeDir = (input.sqrMagnitude > 0.01f ? input : lastMoveDir).normalized;
            knockbackVel = Vector3.zero; controlLock = 0f; // рывок гасит толчок — это спасение
        }

        Vector3 horizontal;
        if (dodgeTimer > 0f)
        {
            // Рывок — взрывной импульс, льду не подвластен (читается как «срыв» с места).
            dodgeTimer -= Time.deltaTime;
            horizontal = dodgeDir * dodgeSpeed;
            horizontalVel = horizontal;
        }
        else
        {
            // Инерция скорости: на земле почти мгновенно, на льду — скользим.
            bool onIce = surface != null && surface.OnIce;
            float accel = onIce ? accelIce : accelGround;
            Vector3 target = input * moveSpeed * hasteMult;
            horizontalVel = Vector3.MoveTowards(horizontalVel, target, accel * Time.deltaTime);
            horizontal = horizontalVel;
        }

        // Лёгкая гравитация, чтобы прилипать к полу.
        if (cc.isGrounded && verticalVel < 0f) verticalVel = -2f;
        verticalVel += gravity * Time.deltaTime;

        // Внешний импульс (толчок Вытеснителя) — добавляется поверх и затухает.
        horizontal += knockbackVel;
        knockbackVel = Vector3.Lerp(knockbackVel, Vector3.zero, knockbackDamping * Time.deltaTime);

        Vector3 velocity = horizontal + Vector3.up * verticalVel;
        cc.Move(velocity * Time.deltaTime);

        // Поворот к направлению движения.
        Vector3 face = dodgeTimer > 0f ? dodgeDir : input;
        if (face.sqrMagnitude > 0.01f)
        {
            Quaternion target = Quaternion.LookRotation(face, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
        }
    }

    // Временное ускорение (бафф «На себя + Разогнать»).
    public void AddHaste(float mult, float duration)
    {
        hasteMult = Mathf.Max(hasteMult, mult);
        hasteTimer = Mathf.Max(hasteTimer, duration);
    }

    // Внешнее отбрасывание (толчок Вытеснителя, взрыв среды).
    public void Knockback(Vector3 dir, float force)
    {
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;
        knockbackVel = dir.normalized * force;
        horizontalVel = Vector3.zero;     // гасим текущий ход
        controlLock = 0.35f;              // короткая потеря управления
    }
}
