using System;
using System.Collections.Generic;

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
    public static HashSet<string> AcquiredGongfaNames { get; } = new(StringComparer.Ordinal);
    public static HashSet<string> LearnedNeigongNames { get; } = new(StringComparer.Ordinal);

    // 已学内功共同形成不可在战中补回的储备内力。
    public static int InnerPowerPerNeigong { get; set; } = 100;
    public static int BaseCombatQi { get; set; } = 100;
    public static string InnerPowerElement { get; set; } = "混元";

    public static int LearnedNeigongCount => LearnedNeigongNames.Count;
    public static int InnerPowerCapacity => Math.Max(1, LearnedNeigongCount) * InnerPowerPerNeigong;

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
