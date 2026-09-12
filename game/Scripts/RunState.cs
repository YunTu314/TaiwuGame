using System;

namespace TaiwuGame;

public static class RunState
{
    public const int MaxGongfaSlots = 5;
    public const int MaxGridCapacity = 12;

    public static string MainNeigongName { get; set; } = string.Empty;
    public static string?[] EquippedGongfaNames { get; } = new string?[MaxGongfaSlots];
    public static int Year { get; set; } = 1;
    public static int Month { get; set; }
    public static bool LoadoutInitialized { get; set; }

    public static void AdvanceMonth()
    {
        Month++;
        if (Month < 12)
        {
            return;
        }

        Month = 0;
        Year++;
    }

    public static void ClearEquippedGongfa()
    {
        Array.Fill(EquippedGongfaNames, null);
    }
}
