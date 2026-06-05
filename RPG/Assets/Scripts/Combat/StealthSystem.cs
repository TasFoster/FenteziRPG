using UnityEngine;

// Скрытность кастера (эффект «Скрыть» на себя). Пока активна — враги теряют цель.
public class StealthSystem : MonoBehaviour
{
    float until = -1f;
    public bool Hidden => Time.time < until;
    public void Hide(float duration) => until = Mathf.Max(until, Time.time + duration);
}
