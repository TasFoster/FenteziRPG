// Глобальный флаг режима: арена ⇄ верстак (Фаза 4). Когда верстак открыт —
// движение и касты на арене заморожены.
public static class GameMode
{
    public static bool WorkbenchOpen = false;
    public static bool RadialOpen = false; // колесо выбора доп.спела (Фаза «UX каста»)
}
