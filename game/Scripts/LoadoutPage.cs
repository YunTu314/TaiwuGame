using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class LoadoutPage : Control
{
    private static readonly string[] Categories = { "摧破", "轻灵", "护体", "奇窍" };
    private readonly List<JsonObject> _catalog = new();
    private readonly List<JsonObject> _choices = new();
    private readonly Button[] _innerButtons = new Button[4];
    private VBoxContainer _slotRows = null!;
    private RichTextLabel _innerPowerOverview = null!;
    private string? _selectedEquippedName;
    private ItemList _available = null!;
    private OptionButton _category = null!;
    private ColorRect _pickerShade = null!;
    private PanelContainer _pickerPanel = null!;
    private RichTextLabel _choiceDetails = null!;
    private Button _equipChoiceButton = null!;
    private int _selectedChoice = -1;
    private Label _summary = null!;
    private Label _hint = null!;
    private string _target = "combat";

    public override void _Ready()
    {
        JsonArray entries = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/gongfa.json"))?["entries"]?.AsArray() ?? new();
        _catalog.AddRange(entries.OfType<JsonObject>());
        VBoxContainer page = UiFactory.Page(this, "功 法 配 置", "以主辅内功建立栏位，用储备内力驱动已装备功法");
        _summary = UiFactory.Label("", 16, new Color(0.65f, 0.84f, 0.76f)); page.AddChild(_summary);
        BuildLoadout(page);
        BuildPickerOverlay();
        Button back = UiFactory.Button("保存并返回江湖", 220); back.Pressed += Back; page.AddChild(back);
        RefreshAll();
    }

    private void BuildLoadout(VBoxContainer page)
    {
        VBoxContainer innerSection = new(); innerSection.AddThemeConstantOverride("separation", 6); page.AddChild(innerSection);
        innerSection.AddChild(UiFactory.Label("运转内功", 19, new Color(0.91f, 0.75f, 0.43f)));
        HBoxContainer innerBar = new(); innerBar.AddThemeConstantOverride("separation", 10); innerSection.AddChild(innerBar);
        VBoxContainer main = new() { CustomMinimumSize = new Vector2(290, 0) }; main.AddChild(UiFactory.Label("主运内功", 14, new Color(0.78f, 0.62f, 0.35f))); innerBar.AddChild(main);
        _innerButtons[0] = UiFactory.Button("", 290); _innerButtons[0].CustomMinimumSize = new Vector2(290, 54); _innerButtons[0].Pressed += () => SelectInner(0); main.AddChild(_innerButtons[0]);
        VBoxContainer auxiliaries = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; auxiliaries.AddChild(UiFactory.Label("辅运内功　最多三门", 14, new Color(0.62f, 0.72f, 0.68f))); innerBar.AddChild(auxiliaries);
        HBoxContainer auxiliarySlots = new(); auxiliarySlots.AddThemeConstantOverride("separation", 8); auxiliaries.AddChild(auxiliarySlots);
        for (int i = 1; i < 4; i++) { int captured = i; _innerButtons[i] = UiFactory.Button("", 0); _innerButtons[i].SizeFlagsHorizontal = SizeFlags.ExpandFill; _innerButtons[i].CustomMinimumSize = new Vector2(170, 54); _innerButtons[i].Pressed += () => SelectInner(captured); auxiliarySlots.AddChild(_innerButtons[i]); }
        page.AddChild(new HSeparator());

        HBoxContainer body = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 16); page.AddChild(body);
        VBoxContainer power = new() { CustomMinimumSize = new Vector2(285, 0) }; power.AddThemeConstantOverride("separation", 7); body.AddChild(power);
        power.AddChild(UiFactory.Label("内力根基", 19, new Color(0.91f, 0.75f, 0.43f)));
        power.AddChild(UiFactory.Label("已学内功共同提供战前储备内力", 13, new Color(0.58f, 0.59f, 0.56f)));
        _innerPowerOverview = new RichTextLabel { BbcodeEnabled = true, FitContent = false, SizeFlagsVertical = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(285, 190) };
        _innerPowerOverview.AddThemeFontSizeOverride("normal_font_size", 15); power.AddChild(_innerPowerOverview);
        body.AddChild(new VSeparator());

        VBoxContainer equipped = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; equipped.AddThemeConstantOverride("separation", 5); body.AddChild(equipped);
        equipped.AddChild(UiFactory.Label("已装配功法", 19, new Color(0.91f, 0.75f, 0.43f)));
        _hint = UiFactory.Label("点击空栏装配功法；点击已装备功法后可卸下。", 14, new Color(0.62f, 0.62f, 0.57f)); equipped.AddChild(_hint);
        _slotRows = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        _slotRows.AddThemeConstantOverride("separation", 5); equipped.AddChild(_slotRows);
        Button remove = UiFactory.Button("卸下当前所选", 200); remove.Pressed += RemoveSelected; equipped.AddChild(remove);
    }

    private void BuildPickerOverlay()
    {
        _pickerShade = new ColorRect { Color = new Color(0f, 0f, 0f, 0.78f), Visible = false, ZIndex = 29, MouseFilter = MouseFilterEnum.Stop };
        _pickerShade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_pickerShade);
        _pickerPanel = new PanelContainer { Visible = false, ZIndex = 30 };
        _pickerPanel.AnchorLeft = 0.14f; _pickerPanel.AnchorTop = 0.12f; _pickerPanel.AnchorRight = 0.86f; _pickerPanel.AnchorBottom = 0.88f;
        _pickerPanel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color(0.025f, 0.027f, 0.026f, 0.99f), BorderColor = new Color(0.63f, 0.52f, 0.33f), BorderWidthLeft = 2, BorderWidthTop = 2, BorderWidthRight = 2, BorderWidthBottom = 2, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, ContentMarginLeft = 22, ContentMarginTop = 18, ContentMarginRight = 22, ContentMarginBottom = 18 });
        AddChild(_pickerPanel);
        VBoxContainer layout = new(); layout.AddThemeConstantOverride("separation", 10); _pickerPanel.AddChild(layout);
        HBoxContainer top = new(); layout.AddChild(top); Label title = UiFactory.Label("选择已获得的功法", 23, new Color(0.94f, 0.76f, 0.43f)); title.SizeFlagsHorizontal = SizeFlags.ExpandFill; top.AddChild(title);
        _category = new OptionButton { CustomMinimumSize = new Vector2(150, 40) }; foreach (string c in Categories) _category.AddItem(c); _category.ItemSelected += _ => { _target = "combat"; RefreshChoices(); }; top.AddChild(_category);
        Button close = UiFactory.Button("关闭 ×", 100); close.Pressed += ClosePicker; top.AddChild(close);
        HBoxContainer content = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; content.AddThemeConstantOverride("separation", 14); layout.AddChild(content);
        _available = new ItemList { CustomMinimumSize = new Vector2(430, 0), SizeFlagsVertical = SizeFlags.ExpandFill }; _available.AddThemeFontSizeOverride("font_size", 16); _available.ItemSelected += ShowChoiceDetails; _available.ItemActivated += EquipChoice; content.AddChild(_available);
        _choiceDetails = new RichTextLabel { BbcodeEnabled = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill }; _choiceDetails.AddThemeFontSizeOverride("normal_font_size", 16); content.AddChild(_choiceDetails);
        HBoxContainer actions = new() { Alignment = BoxContainer.AlignmentMode.End }; layout.AddChild(actions);
        _equipChoiceButton = UiFactory.Button("装配所选功法", 190); _equipChoiceButton.Disabled = true; _equipChoiceButton.Pressed += () => EquipChoice(_selectedChoice); actions.AddChild(_equipChoiceButton);
    }

    private void SelectInner(int index) { _target = index == 0 ? "main" : $"aux{index - 1}"; RefreshChoices(); OpenPicker(); }
    private void RefreshAll()
    {
        RefreshInnerButtons(); RefreshInnerPowerOverview(); RefreshEquipped(); RefreshSummary();
        if (_pickerPanel.Visible) RefreshChoices();
        else _hint.Text = "点击空栏装配功法；点击已装备功法后可卸下。";
    }

    private void RefreshInnerButtons()
    {
        _innerButtons[0].Text = string.IsNullOrEmpty(RunState.MainNeigongName) ? "＋ 选择主运内功" : $"{RunState.MainNeigongName}\n{SlotText(Find(RunState.MainNeigongName))}";
        for (int i = 0; i < 3; i++) { string? name = RunState.AuxiliaryNeigongNames[i]; _innerButtons[i + 1].Text = name is null ? $"＋ 辅运 {i + 1}" : $"{name}\n{SlotText(Find(name))}"; }
    }

    private void RefreshInnerPowerOverview()
    {
        List<string> learned = RunState.LearnedNeigongNames.OrderBy(n => n).ToList();
        string rows = learned.Count == 0
            ? $"[color=#aaa79c]初始内力根基[/color]　+{RunState.InnerPowerPerNeigong}"
            : string.Join("\n\n", learned.Select(name => $"[color=#d8c48c]《{name}》[/color]\n{Get(Find(name), "element")}内力　+{RunState.InnerPowerPerNeigong}"));
        _innerPowerOverview.Text = $"[font_size=24][color=#76b8a5]{RunState.InnerPowerCapacity}[/color][/font_size]　储备内力上限\n\n{rows}";
    }

    private void RefreshEquipped()
    {
        foreach (Node child in _slotRows.GetChildren()) { _slotRows.RemoveChild(child); child.QueueFree(); }
        int[] capacities = Capacities(); int[] allocations = Allocations();
        for (int categoryIndex = 0; categoryIndex < Categories.Length; categoryIndex++)
        {
            string category = Categories[categoryIndex]; List<JsonObject> equipped = EquippedOf(category);
            VBoxContainer group = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; group.AddThemeConstantOverride("separation", 3); _slotRows.AddChild(group);
            HBoxContainer lane = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; lane.AddThemeConstantOverride("separation", 8); group.AddChild(lane);
            VBoxContainer labels = new() { CustomMinimumSize = new Vector2(74, 0) }; lane.AddChild(labels); labels.AddChild(UiFactory.Label(category, 16, QiColor(categoryIndex))); labels.AddChild(UiFactory.Label($"{equipped.Count}/{capacities[categoryIndex]}", 13, new Color(0.57f, 0.58f, 0.54f)));
            int capturedCategory = categoryIndex;
            VBoxContainer universalActions = new() { CustomMinimumSize = new Vector2(82, 0) }; universalActions.AddThemeConstantOverride("separation", 3); lane.AddChild(universalActions);
            Button addUniversal = UiFactory.Button("＋万用", 82); addUniversal.CustomMinimumSize = new Vector2(82, 27); addUniversal.Disabled = allocations.Sum() >= UniversalSlots(); addUniversal.Pressed += () => ChangeAllocation(capturedCategory, 1); universalActions.AddChild(addUniversal);
            Button reclaimUniversal = UiFactory.Button("－收回", 82); reclaimUniversal.CustomMinimumSize = new Vector2(82, 27); reclaimUniversal.Disabled = allocations[categoryIndex] == 0; reclaimUniversal.Pressed += () => ChangeAllocation(capturedCategory, -1); universalActions.AddChild(reclaimUniversal);
            HBoxContainer slots = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; slots.AddThemeConstantOverride("separation", 5);
            for (int slot = 0; slot < capacities[categoryIndex]; slot++)
            {
                bool filled = slot < equipped.Count; bool universal = slot >= capacities[categoryIndex] - allocations[categoryIndex]; JsonObject? gongfa = filled ? equipped[slot] : null;
                string marker = universal ? "◇万用" : "◆专用"; Button card = UiFactory.Button(filled ? $"{Get(gongfa, "name")}\n{Get(gongfa, "grade")} · {marker}" : $"● 空栏\n{marker}", 112); card.CustomMinimumSize = new Vector2(112, 54); card.AddThemeColorOverride("font_color", filled ? QiColor(categoryIndex) : new Color(0.5f, 0.5f, 0.47f));
                card.AddThemeStyleboxOverride("normal", SlotStyle(QiColor(categoryIndex), filled, universal));
                card.AddThemeStyleboxOverride("hover", SlotStyle(QiColor(categoryIndex).Lightened(0.18f), true, universal));
                if (filled) { string capturedName = Get(gongfa, "name"); card.Pressed += () => { _selectedEquippedName = capturedName; _hint.Text = $"已选择《{capturedName}》，可点击卸下。"; }; }
                else card.Pressed += () => SelectCombatCategory(capturedCategory);
                slots.AddChild(card);
            }
            ColorRect continuation = new() { Color = new Color(QiColor(categoryIndex).R, QiColor(categoryIndex).G, QiColor(categoryIndex).B, 0.28f), CustomMinimumSize = new Vector2(48, 2), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }; slots.AddChild(continuation);
            lane.AddChild(slots);
        }
    }

    private void RefreshSummary()
    {
        int[] caps = Capacities(); int[] used = Categories.Select(c => EquippedOf(c).Count).ToArray(); int universal = UniversalSlots(); int allocated = Allocations().Sum();
        _summary.Text = $"运转内功 {1 + RunState.AuxiliaryNeigongNames.Count(n => n is not null)} / 4　　储备内力 {RunState.InnerPowerCapacity}　　" + string.Join("　", Categories.Select((c, i) => $"{c} {used[i]}/{caps[i]}")) + $"　　万用 {allocated}/{universal}";
    }

    private void RefreshChoices()
    {
        _available.Clear(); _choices.Clear(); _selectedChoice = -1; _equipChoiceButton.Disabled = true; _choiceDetails.Text = "[center][color=#77766f]选择一门功法查看详细信息[/color][/center]"; bool inner = _target != "combat"; _category.Visible = !inner; string category = Categories[_category.Selected];
        IEnumerable<JsonObject> source = _catalog.Where(g => RunState.AcquiredGongfaNames.Contains(Get(g, "name")) && (inner ? Get(g, "type") == "内功" : CategoryOf(g) == category));
        foreach (JsonObject g in source) { _choices.Add(g); string bonus = inner ? $"　占内功×1　提供 {SlotText(g)}" : ""; string level = string.IsNullOrEmpty(Get(g, "gradeLevel")) ? Get(g, "grade") : $"{Get(g, "gradeLevel")}·{Get(g, "grade")}"; _available.AddItem($"{Get(g, "name")}　{level} · {Get(g, "element")}{bonus}"); }
        _hint.Text = inner ? "选择内功：主运决定当前属性，辅助内功最多三门。" : $"选择{category}功法：当前可用 {Capacities()[Array.IndexOf(Categories, category)]} 格。";
    }

    private void EquipChoice(long index)
    {
        if (index < 0 || index >= _choices.Count) return; string name = Get(_choices[(int)index], "name");
        if (_target == "main")
        {
            string old = RunState.MainNeigongName; RunState.MainNeigongName = name;
            if (HasOverflow()) { RunState.MainNeigongName = old; _hint.Text = "更换后提供的栏位不足，请先卸下超出的功法。"; return; }
        }
        else if (_target.StartsWith("aux"))
        {
            int i = int.Parse(_target[3..]); if (name == RunState.MainNeigongName || RunState.AuxiliaryNeigongNames.Where((_, x) => x != i).Contains(name)) { _hint.Text = "同一门内功不能重复运转。"; return; }
            string? old = RunState.AuxiliaryNeigongNames[i]; RunState.AuxiliaryNeigongNames[i] = name;
            if (HasOverflow()) { RunState.AuxiliaryNeigongNames[i] = old; _hint.Text = "更换后提供的栏位不足，请先卸下超出的功法。"; return; }
        }
        else
        {
            string category = Categories[_category.Selected]; if (RunState.EquippedGongfaNames.Contains(name)) { _hint.Text = "同一功法不能重复装备。"; return; }
            if (EquippedOf(category).Count >= Capacities()[_category.Selected]) { _hint.Text = $"{category}栏位已满，请先扩展栏位或卸下功法。"; return; }
            int empty = Array.FindIndex(RunState.EquippedGongfaNames, n => n is null); if (empty >= 0) RunState.EquippedGongfaNames[empty] = name;
        }
        RefreshAll(); ClosePicker();
    }

    private void RemoveSelected()
    {
        if (_target.StartsWith("aux"))
        {
            int auxiliary = int.Parse(_target[3..]); string? old = RunState.AuxiliaryNeigongNames[auxiliary]; RunState.AuxiliaryNeigongNames[auxiliary] = null;
            if (HasOverflow()) { RunState.AuxiliaryNeigongNames[auxiliary] = old; _hint.Text = "该内功提供的栏位仍被占用，请先卸下对应功法。"; return; }
            RefreshAll(); return;
        }
        if (_target == "main") { _hint.Text = "主运内功不能留空，只能更换。"; return; }
        if (string.IsNullOrEmpty(_selectedEquippedName)) { _hint.Text = "请先在栏位阵列中选择一门已装备功法。"; return; }
        int selected = Array.IndexOf(RunState.EquippedGongfaNames, _selectedEquippedName); if (selected >= 0) RunState.EquippedGongfaNames[selected] = null; _selectedEquippedName = null; RefreshAll();
    }

    private void SelectCombatCategory(int category)
    {
        _target = "combat"; _category.Select(category); RefreshChoices(); OpenPicker();
    }

    private void OpenPicker() { _pickerShade.Visible = true; _pickerPanel.Visible = true; }
    private void ClosePicker()
    {
        _pickerPanel.Visible = false; _pickerShade.Visible = false;
        _hint.Text = "点击空栏装配功法；点击已装备功法后可卸下。";
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (!input.IsActionPressed("ui_cancel")) return;
        if (_pickerPanel.Visible) ClosePicker(); else Back();
        GetViewport().SetInputAsHandled();
    }

    private void ShowChoiceDetails(long index)
    {
        if (index < 0 || index >= _choices.Count) return; _selectedChoice = (int)index; _equipChoiceButton.Disabled = false; JsonObject g = _choices[_selectedChoice];
        string slots = Get(g, "type") == "内功" ? $"\n\n[color=#d6b45d]提供栏位[/color]　{SlotText(g)}" : "";
        _choiceDetails.Text = $"[font_size=26][color=#e8cf91]{Get(g, "name")}[/color][/font_size]\n{Get(g, "gradeLevel")}·{Get(g, "grade")}　{Get(g, "element")}　{Get(g, "type")}{slots}\n\n[color=#70bfae]正练[/color]\n{Get(g, "normalEffect")}\n\n[color=#bd7d77]逆练[/color]\n{Get(g, "reverseEffect")}";
    }

    private void ChangeAllocation(int category, int delta)
    {
        int[] values = Allocations(); if (delta > 0 && values.Sum() >= UniversalSlots()) { _hint.Text = "没有尚未分配的万用栏位。"; return; }
        if (delta < 0 && values[category] <= 0) return;
        if (delta < 0 && EquippedOf(Categories[category]).Count >= Capacities()[category]) { _hint.Text = "该万用栏位上仍有功法，需先卸下。"; return; }
        values[category] += delta; SetAllocations(values); RefreshAll();
    }

    private static Color QiColor(int index) => index switch { 0 => new Color(0.92f, 0.48f, 0.38f), 1 => new Color(0.36f, 0.79f, 0.88f), 2 => new Color(0.45f, 0.78f, 0.5f), _ => new Color(0.74f, 0.53f, 0.88f) };
    private static StyleBoxFlat SlotStyle(Color color, bool filled, bool universal) => new()
    {
        BgColor = new Color(color.R * (filled ? 0.16f : 0.055f), color.G * (filled ? 0.16f : 0.055f), color.B * (filled ? 0.16f : 0.055f), 0.98f),
        BorderColor = universal ? new Color(0.82f, 0.68f, 0.35f, 0.9f) : new Color(color.R, color.G, color.B, 0.72f),
        BorderWidthLeft = 1, BorderWidthTop = 1, BorderWidthRight = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5, CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5,
    };

    private int[] Capacities() { int[] result = { 1, 1, 1, 1 }; foreach (JsonObject inner in ActiveInner()) foreach (JsonNode? slot in inner["slots"]?.AsArray() ?? new()) { int i = Array.IndexOf(Categories, slot?.ToString()); if (i >= 0) result[i]++; } int[] a = Allocations(); for (int i = 0; i < 4; i++) result[i] += a[i]; return result; }
    private int UniversalSlots() => ActiveInner().Sum(g => (g["slots"]?.AsArray() ?? new()).Count(n => n?.ToString() == "万用"));
    private bool HasOverflow() { int[] caps = Capacities(); return Categories.Select((c, i) => EquippedOf(c).Count > caps[i]).Any(v => v) || Allocations().Sum() > UniversalSlots(); }
    private IEnumerable<JsonObject> ActiveInner() { JsonObject? main = Find(RunState.MainNeigongName); if (main is not null) yield return main; foreach (string? n in RunState.AuxiliaryNeigongNames) { JsonObject? g = Find(n); if (g is not null) yield return g; } }
    private List<JsonObject> EquippedOf(string c) => RunState.EquippedGongfaNames.Where(n => n is not null).Select(Find).Where(g => g is not null && CategoryOf(g) == c).Cast<JsonObject>().ToList();
    private int[] Allocations() => new[] { RunState.UniversalToAttack, RunState.UniversalToAgility, RunState.UniversalToDefense, RunState.UniversalToTrick };
    private static void SetAllocations(int[] v) { RunState.UniversalToAttack = v[0]; RunState.UniversalToAgility = v[1]; RunState.UniversalToDefense = v[2]; RunState.UniversalToTrick = v[3]; }
    private static string CategoryOf(JsonObject? g) { string t = Get(g, "type"); return t == "身法" ? "轻灵" : t == "绝技·护体" ? "护体" : t == "绝技·奇窍" ? "奇窍" : "摧破"; }
    private static string SlotText(JsonObject? g) => g is null ? "无额外栏位" : string.Join("、", (g["slots"]?.AsArray() ?? new()).Select(n => n?.ToString()));
    private JsonObject? Find(string? name) => _catalog.FirstOrDefault(g => Get(g, "name") == name);
    private static string Get(JsonObject? g, string k) => g?[k]?.ToString() ?? "";
    private void Back() => GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
}
