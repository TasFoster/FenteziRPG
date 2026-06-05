using UnityEngine;

// Носитель боевых статусов на цели (замедление от Заморозки и т.п.).
// Движение врага/игрока умножает скорость на SpeedMultiplier.
public class StatusReceiver : MonoBehaviour
{
    float slowFactor = 1f;
    float slowUntil = -1f;

    public bool IsSlowed => Time.time < slowUntil;
    public float SpeedMultiplier => IsSlowed ? slowFactor : 1f;

    public void ApplySlow(float factor, float duration)
    {
        // Берём самый сильный из активных эффектов замедления.
        float f = Mathf.Clamp01(factor);
        if (!IsSlowed || f < slowFactor) slowFactor = f;
        slowUntil = Mathf.Max(slowUntil, Time.time + duration);
    }

    // Снятие статусов (эффект «Диспел»).
    public void Cleanse()
    {
        slowUntil = -1f;
        slowFactor = 1f;
    }
}
