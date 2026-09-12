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

    // 战斗准备原型：已学内功共同形成不可在战中补回的内力储备。
    public static int LearnedNeigongCount { get; set; } = 3;
    public static int InnerPowerPerNeigong { get; set; } = 100;
    public static int BaseCombatQi { get; set; } = 100;
    public static int AttackQiPercent { get; set; } = 50;
    public static int InternalRatioPercent { get; set; } = 50;
    public static string InnerPowerElement { get; set; } = "混元";
    public static bool Diagnosed { get; set; }
    public static bool ConsumedMedicine { get; set; }
    public static bool RepairedEquipment { get; set; }

    public static int InnerPowerCapacity => LearnedNeigongCount * InnerPowerPerNeigong;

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

    public static void ResetBattlePreparation()
    {
        Diagnosed = false;
        ConsumedMedicine = false;
        RepairedEquipment = false;
    }
}
