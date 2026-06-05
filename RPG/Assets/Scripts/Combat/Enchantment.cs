using UnityEngine;

// Чары на враге (защитный бафф). Снимаются эффектом «Диспел». Пока активны — режут урон.
public class Enchantment : MonoBehaviour
{
    public float damageMul = 0.5f; // получает вдвое меньше урона
    public bool active = true;

    public float DamageMul => active ? damageMul : 1f;

    public void Strip()
    {
        active = false;
        // визуальный намёк: гасим лёгкое свечение, если есть (оставим на полировку)
    }
}
