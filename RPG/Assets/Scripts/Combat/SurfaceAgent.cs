using UnityEngine;

// Отмечает поверхность под сущностью. Лёд считается перекрытиями триггеров: IceField
// инкрементит/декрементит счётчик при входе/выходе. Движение читает OnIce для скольжения.
public class SurfaceAgent : MonoBehaviour
{
    int iceContacts;

    public bool OnIce => iceContacts > 0;

    public void EnterIce() => iceContacts++;
    public void ExitIce() => iceContacts = Mathf.Max(0, iceContacts - 1);
}
