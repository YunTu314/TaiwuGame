using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class GameBoard : Control
{
    private const int MaxSelectorEntries = 400;

    private static readonly string[] Months =
    {
        "正月", "二月", "三月", "四月", "五月", "六月",
        "七月", "八月", "九月", "十月", "冬月", "腊月",
    };

    private readonly List<JsonObject> _gongfaCatalog = new();
    private readonly List<JsonObject> _selectorEntries = new();

    private Label _dateLabel = null!;
    private Label _resultLabel = null!;
    private Label _capacityLabel = null!;
    private Label _compactLoadoutLabel = null!;
    private Button _mainNeigongButton = null!;
    private Button[] _gongfaSlotButtons = null!;
    private PanelContainer _selectorPanel = null!;
    private Label _selectorTitle = null!;
    private Label _selectorHint = null!;
    private LineEdit _selectorSearch = null!;
    private ItemList _selectorList = null!;
    private RichTextLabel _selectorDetails = null!;
    private Button _equipButton = null!;
    private Button _removeButton = null!;
    private int _editingSlot = -2;
    private int _selectedCandidateIndex = -1;
    private bool _resolving;

    public override void _Ready()
    {
        BindNodes();
        LoadGongfaCatalog();
        InitializeDefaultLoadout();
        ConnectSignals();
        UpdateDate();
        UpdateLoadoutDisplay();
        GetNode<Label>("PlayerPanel/PlayerInfo/StatusRow/Rank").Text = $"{RunState.SelectedSectName}弟子 · 九品";
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        if (_selectorPanel.Visible)
        {
            CloseSelector();
        }
        else
        {
            ReturnToMainMenu();
        }
    }

    private void BindNodes()
    {
        _dateLabel = GetNode<Label>("%DateLabel");
        _resultLabel = GetNode<Label>("%EventResult");
        _capacityLabel = GetNode<Label>("%CapacityLabel");
        _compactLoadoutLabel = GetNode<Label>("%CompactLoadoutLabel");
        _mainNeigongButton = GetNode<Button>("%MainNeigongButton");
        _gongfaSlotButtons = Enumerable.Range(1, 5)
            .Select(index => GetNode<Button>($"%GongfaSlot{index}"))
            .ToArray();

        _selectorPanel = GetNode<PanelContainer>("%GongfaSelector");
        _selectorTitle = GetNode<Label>("%SelectorTitle");
        _selectorHint = GetNode<Label>("%SelectorHint");
        _selectorSearch = GetNode<LineEdit>("%SelectorSearch");
        _selectorList = GetNode<ItemList>("%SelectorList");
        _selectorDetails = GetNode<RichTextLabel>("%SelectorDetails");
        _equipButton = GetNode<Button>("%EquipButton");
        _removeButton = GetNode<Button>("%RemoveButton");
    }

    private void ConnectSignals()
    {
        GetNode<Button>("%MerchantEvent").Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/Shop.tscn");
        GetNode<Button>("%BattleEvent").Pressed += StartBattle;
        GetNode<Button>("%RestEvent").Pressed += () => ResolveEncounter(
            "你在瀑布旁吐纳静修。旧伤渐愈，下一场战斗开始时获得护体。");

        GetNode<Button>("%CodexButton").Pressed += () =>
        {
            RunState.CodexReturnScene = "res://Scenes/GameBoard.tscn";
            GetTree().ChangeSceneToFile("res://Scenes/Codex.tscn");
        };
        GetNode<Button>("%HomeButton").Pressed += ReturnToMainMenu;

        _mainNeigongButton.Pressed += OpenLoadoutPage;
        for (int index = 0; index < _gongfaSlotButtons.Length; index++)
        {
            _gongfaSlotButtons[index].Pressed += OpenLoadoutPage;
        }

        GetNode<Button>("%ClearLoadoutButton").Pressed += ClearLoadout;
        GetNode<Button>("%Slot1").Pressed += () => OpenInfoPage("inventory");
        GetNode<Button>("%Slot2").Pressed += () => OpenInfoPage("character");
        GetNode<Button>("%Slot3").Pressed += () => OpenInfoPage("map");
        GetNode<Button>("%CloseSelectorButton").Pressed += CloseSelector;
        _selectorSearch.TextChanged += _ => RefreshSelectorList();
        _selectorList.ItemSelected += SelectCandidate;
        _equipButton.Pressed += EquipSelectedCandidate;
        _removeButton.Pressed += RemoveCurrentGongfa;
    }

    private void LoadGongfaCatalog()
    {
        string json = Godot.FileAccess.GetFileAsString("res://Data/gongfa.json");
        try
        {
            JsonArray entries = JsonNode.Parse(json)?["entries"]?.AsArray() ?? new JsonArray();
            _gongfaCatalog.AddRange(entries.OfType<JsonObject>());
        }
        catch (Exception exception)
        {
            GD.PushError($"功法数据读取失败：{exception.Message}");
        }
    }

    private void InitializeDefaultLoadout()
    {
        if (RunState.LoadoutInitialized || _gongfaCatalog.Count == 0)
        {
            return;
        }

        JsonObject? main = _gongfaCatalog.FirstOrDefault(gongfa =>
            Get(gongfa, "sectId") == RunState.SelectedSectId &&
            Get(gongfa, "type") == "内功" &&
            Get(gongfa, "grade") == "九品")
            ?? _gongfaCatalog.FirstOrDefault(gongfa => Get(gongfa, "type") == "内功");

        if (main is null)
        {
            return;
        }

        RunState.MainNeigongName = Get(main, "name");
        RunState.AcquiredGongfaNames.Add(RunState.MainNeigongName);
        RunState.LearnedNeigongNames.Add(RunState.MainNeigongName);
        string sectId = Get(main, "sectId");
        List<JsonObject> defaults = _gongfaCatalog
            .Where(gongfa =>
                Get(gongfa, "sectId") == sectId &&
                Get(gongfa, "grade") == "九品" &&
                Get(gongfa, "type") != "内功")
            .OrderBy(gongfa => DefaultTypeOrder(Get(gongfa, "type")))
            .Take(5)
            .ToList();

        Dictionary<string, int> capacities = new() { ["摧破"] = 1, ["轻灵"] = 1, ["护体"] = 1, ["奇窍"] = 1 };
        foreach (JsonNode? slot in main["slots"]?.AsArray() ?? new JsonArray())
        {
            string category = slot?.ToString() ?? "";
            if (capacities.ContainsKey(category)) capacities[category]++;
        }
        Dictionary<string, int> used = new() { ["摧破"] = 0, ["轻灵"] = 0, ["护体"] = 0, ["奇窍"] = 0 };
        int equippedIndex = 0;
        foreach (JsonObject gongfa in defaults)
        {
            string name = Get(gongfa, "name");
            RunState.AcquiredGongfaNames.Add(name);
            string category = CombatCategory(Get(gongfa, "type"));
            if (used[category] >= capacities[category]) continue;
            RunState.EquippedGongfaNames[equippedIndex++] = name;
            used[category]++;
        }

        RunState.LoadoutInitialized = true;
    }

    private void UpdateLoadoutDisplay()
    {
        JsonObject? main = FindGongfa(RunState.MainNeigongName);
        _mainNeigongButton.Text = main is null
            ? "主运内功\n点击选择"
            : $"主运内功　{Get(main, "name")}\n{Get(main, "sectName")} · {Get(main, "grade")} · {Get(main, "element")}";

        for (int index = 0; index < _gongfaSlotButtons.Length; index++)
        {
            JsonObject? gongfa = FindGongfa(RunState.EquippedGongfaNames[index]);
            _gongfaSlotButtons[index].Text = gongfa is null
                ? $"＋ 功法位 {index + 1}"
                : $"{index + 1}. {Get(gongfa, "name")}\n{Get(gongfa, "type")} · {Get(gongfa, "grade")} · 占格 {GridCost(gongfa)}";
        }

        int used = UsedGridCapacity();
        _capacityLabel.Text = "分类栏位 · 点击配置";
        _capacityLabel.Modulate = new Color(0.68f, 0.84f, 0.76f);
        string equippedNames = string.Join("\n", RunState.EquippedGongfaNames.Where(name => !string.IsNullOrEmpty(name)).Select(name => $"· {name}"));
        _compactLoadoutLabel.Text = string.IsNullOrEmpty(equippedNames) ? "尚未装备其他功法" : equippedNames;
    }

    private void OpenSelector(int slotIndex)
    {
        _editingSlot = slotIndex;
        _selectedCandidateIndex = -1;
        _selectorTitle.Text = slotIndex < 0 ? "选择主运内功" : $"配置功法位 {slotIndex + 1}";
        _selectorSearch.Text = string.Empty;
        _selectorHint.Text = slotIndex < 0
            ? "主运内功是整套构筑的发动机，当前原型每三秒完成一轮周天。"
            : $"可自由选择摧破、轻灵、护体或奇窍功法；总占格不能超过 {RunState.MaxGridCapacity}。";
        _selectorHint.Modulate = Colors.White;
        _removeButton.Visible = slotIndex >= 0 && RunState.EquippedGongfaNames[slotIndex] is not null;
        _equipButton.Disabled = true;
        _selectorDetails.Text = "[center][color=#918b7e]从左侧选择一门功法查看详情[/color][/center]";
        _selectorPanel.Visible = true;
        RefreshSelectorList();
    }

    private void RefreshSelectorList()
    {
        if (!_selectorPanel.Visible)
        {
            return;
        }

        _selectorList.Clear();
        _selectorEntries.Clear();
        _selectedCandidateIndex = -1;
        _equipButton.Disabled = true;

        string query = _selectorSearch.Text.Trim();
        string mainSectId = Get(FindGongfa(RunState.MainNeigongName), "sectId");
        IEnumerable<JsonObject> candidates = _gongfaCatalog.Where(gongfa =>
            RunState.AcquiredGongfaNames.Contains(Get(gongfa, "name")) &&
            (_editingSlot < 0 ? Get(gongfa, "type") == "内功" : Get(gongfa, "type") != "内功"));

        if (!string.IsNullOrEmpty(query))
        {
            candidates = candidates.Where(gongfa => SearchText(gongfa).Contains(
                query, StringComparison.CurrentCultureIgnoreCase));
        }

        candidates = candidates
            .OrderBy(gongfa => Get(gongfa, "sectId") == mainSectId ? 0 : 1)
            .ThenBy(gongfa => GradeRank(Get(gongfa, "grade")))
            .ThenBy(gongfa => Get(gongfa, "type"))
            .ThenBy(gongfa => Get(gongfa, "name"));

        foreach (JsonObject gongfa in candidates.Take(MaxSelectorEntries))
        {
            _selectorEntries.Add(gongfa);
            _selectorList.AddItem(
                $"{Get(gongfa, "name")}　{Get(gongfa, "grade")} · {Get(gongfa, "type")}　{Get(gongfa, "sectName")}　占{GridCost(gongfa)}");
        }
    }

    private void SelectCandidate(long index)
    {
        if (index < 0 || index >= _selectorEntries.Count)
        {
            return;
        }

        _selectedCandidateIndex = (int)index;
        JsonObject gongfa = _selectorEntries[_selectedCandidateIndex];
        int projectedCapacity = UsedGridCapacity();
        if (_editingSlot >= 0)
        {
            projectedCapacity -= GridCost(FindGongfa(RunState.EquippedGongfaNames[_editingSlot]));
            projectedCapacity += GridCost(gongfa);
        }

        _selectorDetails.Text = FormatGongfa(gongfa, projectedCapacity);
        _selectorDetails.ScrollToLine(0);
        _equipButton.Disabled = false;
    }

    private void EquipSelectedCandidate()
    {
        if (_selectedCandidateIndex < 0 || _selectedCandidateIndex >= _selectorEntries.Count)
        {
            return;
        }

        JsonObject candidate = _selectorEntries[_selectedCandidateIndex];
        string candidateName = Get(candidate, "name");
        if (_editingSlot < 0)
        {
            RunState.MainNeigongName = candidateName;
            UpdateLoadoutDisplay();
            CloseSelector();
            return;
        }

        bool duplicate = RunState.EquippedGongfaNames
            .Where((_, index) => index != _editingSlot)
            .Any(name => name == candidateName);
        if (duplicate)
        {
            ShowSelectorError("同一门功法不能重复装备。请选择其他功法。");
            return;
        }

        int projectedCapacity = UsedGridCapacity()
            - GridCost(FindGongfa(RunState.EquippedGongfaNames[_editingSlot]))
            + GridCost(candidate);
        if (projectedCapacity > RunState.MaxGridCapacity)
        {
            ShowSelectorError($"需要 {projectedCapacity} 个运功格，超过当前上限 {RunState.MaxGridCapacity}。请先卸下其他功法。");
            return;
        }

        RunState.EquippedGongfaNames[_editingSlot] = candidateName;
        UpdateLoadoutDisplay();
        CloseSelector();
    }

    private void RemoveCurrentGongfa()
    {
        if (_editingSlot < 0)
        {
            return;
        }

        RunState.EquippedGongfaNames[_editingSlot] = null;
        UpdateLoadoutDisplay();
        CloseSelector();
    }

    private void ClearLoadout()
    {
        RunState.ClearEquippedGongfa();
        UpdateLoadoutDisplay();
        _resultLabel.Text = "已卸下所有辅运功法。点击左侧功法位即可重新搭配。";
    }

    private void ShowSelectorError(string message)
    {
        _selectorHint.Text = message;
        _selectorHint.Modulate = new Color(1.0f, 0.45f, 0.4f);
    }

    private void CloseSelector()
    {
        _selectorPanel.Visible = false;
        _editingSlot = -2;
    }

    private async void ResolveEncounter(string result)
    {
        if (_resolving)
        {
            return;
        }

        _resolving = true;
        _resultLabel.Text = result;
        _resultLabel.Modulate = new Color(1, 1, 1, 0);
        Tween messageTween = CreateTween();
        messageTween.TweenProperty(_resultLabel, "modulate:a", 1.0f, 0.3);
        await ToSignal(GetTree().CreateTimer(0.65), SceneTreeTimer.SignalName.Timeout);
        RunState.AdvanceMonth();
        RunState.SaveMonthly();
        UpdateDate();
        _resolving = false;
    }

    private void StartBattle()
    {
        if (_resolving)
        {
            return;
        }

        GetTree().ChangeSceneToFile("res://Scenes/BattleTest.tscn");
    }

    private void OpenLoadoutPage() => GetTree().ChangeSceneToFile("res://Scenes/LoadoutPage.tscn");

    private void OpenInfoPage(string kind)
    {
        RunState.InfoPageKind = kind;
        GetTree().ChangeSceneToFile("res://Scenes/InfoPage.tscn");
    }

    private void UpdateDate()
    {
        _dateLabel.Text = $"初元{ToChineseNumber(RunState.Year)}年 · {Months[RunState.Month]}";
    }

    private int UsedGridCapacity()
    {
        return RunState.EquippedGongfaNames.Sum(name => GridCost(FindGongfa(name)));
    }

    private JsonObject? FindGongfa(string? name)
    {
        return string.IsNullOrEmpty(name)
            ? null
            : _gongfaCatalog.FirstOrDefault(gongfa => Get(gongfa, "name") == name);
    }

    private static int GridCost(JsonObject? gongfa)
    {
        return gongfa is not null && int.TryParse(Get(gongfa, "gridSize"), out int cost)
            ? Math.Max(1, cost)
            : 0;
    }

    private static int DefaultTypeOrder(string type)
    {
        if (type == "身法") return 1;
        if (type == "绝技·护体") return 2;
        if (type == "绝技·奇窍") return 3;
        return 0;
    }

    private static string CombatCategory(string type) => type == "身法" ? "轻灵" : type == "绝技·护体" ? "护体" : type == "绝技·奇窍" ? "奇窍" : "摧破";

    private static int GradeRank(string grade)
    {
        string[] grades = { "一品", "二品", "三品", "四品", "五品", "六品", "七品", "八品", "九品" };
        int index = Array.IndexOf(grades, grade);
        return index < 0 ? 99 : index;
    }

    private static string SearchText(JsonObject gongfa)
    {
        return $"{Get(gongfa, "name")} {Get(gongfa, "sectName")} {Get(gongfa, "type")} {Get(gongfa, "grade")} {Get(gongfa, "element")} {Get(gongfa, "normalEffect")} {Get(gongfa, "reverseEffect")}";
    }

    private static string FormatGongfa(JsonObject gongfa, int projectedCapacity)
    {
        StringBuilder text = new();
        text.AppendLine($"[font_size=27][color=#ecd79d]{Escape(Get(gongfa, "name"))}[/color][/font_size]");
        text.AppendLine($"[color=#aeb5ad]{Escape(Get(gongfa, "sectName"))} · {Escape(Get(gongfa, "grade"))} {Escape(Get(gongfa, "type"))} · {Escape(Get(gongfa, "element"))}[/color]");
        text.AppendLine();
        text.AppendLine($"[color=#d9b866]占用运功格[/color]　{GridCost(gongfa)}");
        text.AppendLine($"[color=#d9b866]装备后总占格[/color]　{projectedCapacity} / {RunState.MaxGridCapacity}");
        if (!string.IsNullOrEmpty(Get(gongfa, "castTime")))
        {
            text.AppendLine($"[color=#d9b866]施展时间[/color]　{Escape(Get(gongfa, "castTime"))} 秒");
        }

        text.AppendLine();
        text.AppendLine("[color=#62d9ad]正练效果[/color]");
        text.AppendLine(Escape(Get(gongfa, "normalEffect", "暂无记录")));
        text.AppendLine();
        text.AppendLine("[color=#ef8292]逆练效果[/color]");
        text.Append(Escape(Get(gongfa, "reverseEffect", "暂无记录")));
        return text.ToString();
    }

    private static string Get(JsonObject? entry, string key, string fallback = "")
    {
        string? value = entry?[key]?.ToString();
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string Escape(string value) => value.Replace("[", "［").Replace("]", "］");

    private void ReturnToMainMenu()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }

    private static string ToChineseNumber(int value)
    {
        string[] numbers = { "零", "一", "二", "三", "四", "五", "六", "七", "八", "九", "十" };
        return value >= 0 && value < numbers.Length ? numbers[value] : value.ToString();
    }
}
