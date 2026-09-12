using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Godot;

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
    public static string SelectedSectId { get; set; } = "shaolin";
    public static string SelectedSectName { get; set; } = "少林派";
    public static string CodexReturnScene { get; set; } = "res://Scenes/MainMenu.tscn";
    public static string InfoPageKind { get; set; } = "character";
    public static string BattleResultTitle { get; set; } = string.Empty;
    public static string BattleResultDescription { get; set; } = string.Empty;
    public static Dictionary<string, BattleRecord> LastBattleRecords { get; } = new();
    public static HashSet<string> AcquiredGongfaNames { get; } = new(StringComparer.Ordinal);
    public static HashSet<string> LearnedNeigongNames { get; } = new(StringComparer.Ordinal);

    // 已学内功共同形成不可在战中补回的储备内力。
    public static int InnerPowerPerNeigong { get; set; } = 100;
    public static int BaseCombatQi { get; set; } = 100;
    public static string InnerPowerElement { get; set; } = "混元";

    public static int LearnedNeigongCount => LearnedNeigongNames.Count;
    public static int InnerPowerCapacity => Math.Max(1, LearnedNeigongCount) * InnerPowerPerNeigong;
    public static string SavePath => ProjectSettings.GlobalizePath("user://monthly-save.json");
    public static bool HasSave => File.Exists(SavePath);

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

    public static void ResetForNewRun()
    {
        MainNeigongName = string.Empty;
        ClearEquippedGongfa();
        AcquiredGongfaNames.Clear();
        LearnedNeigongNames.Clear();
        LastBattleRecords.Clear();
        Year = 1;
        Month = 0;
        LoadoutInitialized = false;
    }

    public static void SaveMonthly()
    {
        SaveData data = new()
        {
            Year = Year, Month = Month, SelectedSectId = SelectedSectId, SelectedSectName = SelectedSectName,
            MainNeigongName = MainNeigongName, Equipped = EquippedGongfaNames,
            Acquired = new List<string>(AcquiredGongfaNames), LearnedInner = new List<string>(LearnedNeigongNames),
        };
        File.WriteAllText(SavePath, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static bool LoadMonthly()
    {
        if (!HasSave) return false;
        try
        {
            SaveData? data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(SavePath));
            if (data is null) return false;
            Year = data.Year; Month = data.Month; SelectedSectId = data.SelectedSectId; SelectedSectName = data.SelectedSectName;
            MainNeigongName = data.MainNeigongName; ClearEquippedGongfa();
            for (int i = 0; i < Math.Min(MaxGongfaSlots, data.Equipped.Length); i++) EquippedGongfaNames[i] = data.Equipped[i];
            AcquiredGongfaNames.Clear(); AcquiredGongfaNames.UnionWith(data.Acquired);
            LearnedNeigongNames.Clear(); LearnedNeigongNames.UnionWith(data.LearnedInner);
            LoadoutInitialized = true;
            return true;
        }
        catch { return false; }
    }

    public sealed class BattleRecord
    {
        public int Casts { get; set; }
        public float Damage { get; set; }
        public float Defense { get; set; }
        public int Dodges { get; set; }
    }

    private sealed class SaveData
    {
        public int Year { get; set; } = 1;
        public int Month { get; set; }
        public string SelectedSectId { get; set; } = "shaolin";
        public string SelectedSectName { get; set; } = "少林派";
        public string MainNeigongName { get; set; } = string.Empty;
        public string?[] Equipped { get; set; } = new string?[MaxGongfaSlots];
        public List<string> Acquired { get; set; } = new();
        public List<string> LearnedInner { get; set; } = new();
    }

}
