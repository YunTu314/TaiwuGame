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
    private readonly Label[] _qiLabels = new Label[4];
    private VBoxContainer _slotRows = null!;
    private string? _selectedEquippedName;
    private ItemList _available = null!;
    private OptionButton _category = null!;
    private Label _summary = null!;
    private Label _hint = null!;
    private string _target = "combat";

    public override void _Ready()
    {
        JsonArray entries = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/gongfa.json"))?["entries"]?.AsArray() ?? new();
        _catalog.AddRange(entries.OfType<JsonObject>());
        VBoxContainer page = UiFactory.Page(this, "功 法 配 置", "配置运转内功、战斗功法、分类栏位与四类真气");
        _summary = UiFactory.Label("", 16, new Color(0.65f, 0.84f, 0.76f)); page.AddChild(_summary);
        TabContainer tabs = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; tabs.AddThemeFontSizeOverride("font_size", 18); page.AddChild(tabs);
        BuildSlotsTab(tabs);
        BuildQiTab(tabs);
        Button back = UiFactory.Button("保存并返回江湖", 220); back.Pressed += Back; page.AddChild(back);
        RefreshAll(); RefreshQi();
    }

    private void BuildSlotsTab(TabContainer tabs)
    {
        VBoxContainer tab = new() { Name = "功法栏位" }; tab.AddThemeConstantOverride("separation", 9); tabs.AddChild(tab);
        HBoxContainer body = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 16); tab.AddChild(body);

        VBoxContainer left = new() { CustomMinimumSize = new Vector2(240, 0) }; left.AddThemeConstantOverride("separation", 7); body.AddChild(left);
        left.AddChild(UiFactory.Label("内功栏位　初始 6 格", 19, new Color(0.91f, 0.75f, 0.43f)));
        for (int i = 0; i < 4; i++) { int captured = i; _innerButtons[i] = UiFactory.Button("", 230); _innerButtons[i].CustomMinimumSize = new Vector2(230, 48); _innerButtons[i].Pressed += () => SelectInner(captured); left.AddChild(_innerButtons[i]); }
        left.AddChild(UiFactory.Label("万用栏位由右侧各类轨道分配；点击空置的◇万用格即可收回。", 14, new Color(0.62f, 0.62f, 0.57f)));

        VBoxContainer middle = new() { CustomMinimumSize = new Vector2(390, 0) }; middle.AddThemeConstantOverride("separation", 7); body.AddChild(middle);
        middle.AddChild(UiFactory.Label("功法栏位阵列", 18, new Color(0.91f, 0.75f, 0.43f)));
        ScrollContainer slotScroll = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; middle.AddChild(slotScroll);
        _slotRows = new VBoxContainer(); _slotRows.AddThemeConstantOverride("separation", 9); slotScroll.AddChild(_slotRows);
        Button remove = UiFactory.Button("卸下当前所选", 200); remove.Pressed += RemoveSelected; middle.AddChild(remove);

        VBoxContainer right = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; right.AddThemeConstantOverride("separation", 8); body.AddChild(right);
        HBoxContainer filter = new(); right.AddChild(filter); Label filterLabel = UiFactory.Label("配置类别", 17); filterLabel.CustomMinimumSize = new Vector2(90, 0); filter.AddChild(filterLabel);
        _category = new OptionButton { CustomMinimumSize = new Vector2(180, 42) }; foreach (string c in Categories) _category.AddItem(c); _category.ItemSelected += _ => { _target = "combat"; RefreshChoices(); }; filter.AddChild(_category);
        _hint = UiFactory.Label("双击功法进行装备。", 15); right.AddChild(_hint);
        _available = new ItemList { SizeFlagsVertical = SizeFlags.ExpandFill }; _available.AddThemeFontSizeOverride("font_size", 16); _available.ItemActivated += EquipChoice; right.AddChild(_available);
    }

    private void BuildQiTab(TabContainer tabs)
    {
        VBoxContainer tab = new() { Name = "真气分配" }; tab.AddThemeConstantOverride("separation", 13); tabs.AddChild(tab);
        tab.AddChild(UiFactory.Label("基础真气共 100 点。调整一类真气时，会从奇窍真气或其他类别中调拨。", 16, new Color(0.7f, 0.7f, 0.64f)));
        string[] effects = { "每点使摧破功法造成的伤害 +1%", "每点使所有主动功法的基础运转时间 -1%（最低保留 25%）", "每点使护体功法获得的护体值 +1%", "效果暂未定义，当前只保留分配数值" };
        for (int i = 0; i < 4; i++)
        {
            int captured = i; VBoxContainer card = new(); card.AddThemeConstantOverride("separation", 5); tab.AddChild(card);
            HBoxContainer row = new(); card.AddChild(row); _qiLabels[i] = UiFactory.Label("", 20, QiColor(i)); _qiLabels[i].CustomMinimumSize = new Vector2(220, 0); row.AddChild(_qiLabels[i]);
            Button minus = UiFactory.Button("−5", 70); minus.Pressed += () => ChangeQi(captured, -5); row.AddChild(minus); Button plus = UiFactory.Button("＋5", 70); plus.Pressed += () => ChangeQi(captured, 5); row.AddChild(plus);
            card.AddChild(UiFactory.Label(effects[i], 15));
        }
    }

    private void SelectInner(int index) { _target = index == 0 ? "main" : $"aux{index - 1}"; RefreshChoices(); }
    private void RefreshAll() { RefreshInnerButtons(); RefreshEquipped(); RefreshSummary(); RefreshChoices(); }

    private void RefreshInnerButtons()
    {
        _innerButtons[0].Text = $"主运内功　{RunState.MainNeigongName}";
        for (int i = 0; i < 3; i++) _innerButtons[i + 1].Text = $"辅助内功 {i + 1}　{RunState.AuxiliaryNeigongNames[i] ?? "＋"}";
    }

    private void RefreshEquipped()
    {
        foreach (Node child in _slotRows.GetChildren()) { _slotRows.RemoveChild(child); child.QueueFree(); }
        int[] capacities = Capacities(); int[] allocations = Allocations();
        for (int categoryIndex = 0; categoryIndex < Categories.Length; categoryIndex++)
        {
            string category = Categories[categoryIndex]; List<JsonObject> equipped = EquippedOf(category);
            VBoxContainer group = new(); group.AddThemeConstantOverride("separation", 4); _slotRows.AddChild(group);
            HBoxContainer header = new(); group.AddChild(header); Label title = UiFactory.Label($"{category}　{equipped.Count}/{capacities[categoryIndex]}", 16, QiColor(categoryIndex)); title.CustomMinimumSize = new Vector2(130, 0); title.SizeFlagsHorizontal = SizeFlags.ExpandFill; header.AddChild(title);
            Button addUniversal = UiFactory.Button("＋万用", 82); addUniversal.CustomMinimumSize = new Vector2(82, 30); int capturedCategory = categoryIndex; addUniversal.Pressed += () => ChangeAllocation(capturedCategory, 1); header.AddChild(addUniversal);
            GridContainer slots = new() { Columns = 3 }; slots.AddThemeConstantOverride("h_separation", 5); slots.AddThemeConstantOverride("v_separation", 5); group.AddChild(slots);
            for (int slot = 0; slot < capacities[categoryIndex]; slot++)
            {
                bool filled = slot < equipped.Count; bool universal = slot >= capacities[categoryIndex] - allocations[categoryIndex]; JsonObject? gongfa = filled ? equipped[slot] : null;
                string marker = universal ? "◇万用" : "◆专用"; Button card = UiFactory.Button(filled ? $"{Get(gongfa, "name")}\n{Get(gongfa, "grade")} · {marker}" : $"● 空栏\n{marker}", 120); card.CustomMinimumSize = new Vector2(120, 62); card.AddThemeColorOverride("font_color", filled ? QiColor(categoryIndex) : new Color(0.5f, 0.5f, 0.47f));
                card.AddThemeStyleboxOverride("normal", SlotStyle(QiColor(categoryIndex), filled, universal));
                card.AddThemeStyleboxOverride("hover", SlotStyle(QiColor(categoryIndex).Lightened(0.18f), true, universal));
                if (filled) { string capturedName = Get(gongfa, "name"); card.Pressed += () => { _selectedEquippedName = capturedName; _hint.Text = $"已选择《{capturedName}》，可点击卸下。"; }; }
                else if (universal) card.Pressed += () => ChangeAllocation(capturedCategory, -1);
                else card.Pressed += () => SelectCombatCategory(capturedCategory);
                slots.AddChild(card);
            }
        }
    }

    private void RefreshSummary()
    {
        int[] caps = Capacities(); int[] used = Categories.Select(c => EquippedOf(c).Count).ToArray(); int universal = UniversalSlots(); int allocated = Allocations().Sum();
        _summary.Text = $"内功 {1 + RunState.AuxiliaryNeigongNames.Count(n => n is not null)} / {RunState.BaseInnerSlots}　　" + string.Join("　", Categories.Select((c, i) => $"{c} {used[i]}/{caps[i]}")) + $"　　万用 {allocated}/{universal}";
    }

    private void RefreshChoices()
    {
        _available.Clear(); _choices.Clear(); bool inner = _target != "combat"; string category = Categories[_category.Selected];
        IEnumerable<JsonObject> source = _catalog.Where(g => RunState.AcquiredGongfaNames.Contains(Get(g, "name")) && (inner ? Get(g, "type") == "内功" : CategoryOf(g) == category));
        foreach (JsonObject g in source) { _choices.Add(g); string bonus = inner ? $"　占内功×1　提供 {SlotText(g)}" : ""; string level = string.IsNullOrEmpty(Get(g, "gradeLevel")) ? Get(g, "grade") : $"{Get(g, "gradeLevel")}·{Get(g, "grade")}"; _available.AddItem($"{Get(g, "name")}　{level} · {Get(g, "element")}{bonus}"); }
        _hint.Text = inner ? "选择内功：主运决定当前属性，辅助内功最多三门。双击装备。" : $"选择{category}功法：当前可用 {Capacities()[Array.IndexOf(Categories, category)]} 格。双击装备。";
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
        RefreshAll();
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
        _target = "combat"; _category.Select(category); RefreshChoices();
    }

    private void ChangeAllocation(int category, int delta)
    {
        int[] values = Allocations(); if (delta > 0 && values.Sum() >= UniversalSlots()) { _hint.Text = "没有尚未分配的万用栏位。"; return; }
        if (delta < 0 && values[category] <= 0) return;
        if (delta < 0 && EquippedOf(Categories[category]).Count >= Capacities()[category]) { _hint.Text = "该万用栏位上仍有功法，需先卸下。"; return; }
        values[category] += delta; SetAllocations(values); RefreshAll();
    }

    private void ChangeQi(int category, int delta)
    {
        int[] values = QiValues();
        if (delta > 0)
        {
            int donor = category != 3 && values[3] >= delta ? 3 : Enumerable.Range(0, 4).Where(i => i != category).OrderByDescending(i => values[i]).First();
            if (values[donor] < delta || values[category] + delta > 100) return;
            values[donor] -= delta; values[category] += delta;
        }
        else
        {
            if (values[category] < -delta) return; int receiver = category == 3 ? 0 : 3;
            values[category] += delta; values[receiver] -= delta;
        }
        SetQiValues(values); RefreshQi();
    }

    private void RefreshQi()
    {
        int[] values = QiValues();
        for (int i = 0; i < 4; i++) _qiLabels[i].Text = $"{Categories[i]}真气　{values[i]}";
    }

    private static int[] QiValues() => new[] { RunState.AttackQi, RunState.AgilityQi, RunState.DefenseQi, RunState.TrickQi };
    private static void SetQiValues(int[] v) { RunState.AttackQi = v[0]; RunState.AgilityQi = v[1]; RunState.DefenseQi = v[2]; RunState.TrickQi = v[3]; }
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
    private static string SlotText(JsonObject g) => string.Join("、", (g["slots"]?.AsArray() ?? new()).Select(n => n?.ToString()));
    private JsonObject? Find(string? name) => _catalog.FirstOrDefault(g => Get(g, "name") == name);
    private static string Get(JsonObject? g, string k) => g?[k]?.ToString() ?? "";
    private void Back() => GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
}
