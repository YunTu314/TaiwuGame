using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class LoadoutPage : Control
{
    private readonly List<JsonObject> _catalog = new();
    private readonly List<JsonObject> _visible = new();
    private readonly List<Button> _slots = new();
    private ItemList _list = null!;
    private Label _hint = null!;
    private int _slot = -1;

    public override void _Ready()
    {
        JsonArray entries = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/gongfa.json"))?["entries"]?.AsArray() ?? new(); _catalog.AddRange(entries.OfType<JsonObject>());
        VBoxContainer page = UiFactory.Page(this, "运 功 配 置", "只可装备本局已经获得的功法；主运内功不占格，其他功法总计最多 12 格");
        HBoxContainer body = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; body.AddThemeConstantOverride("separation", 20); page.AddChild(body);
        VBoxContainer equipped = new() { CustomMinimumSize = new Vector2(480, 0) }; equipped.AddThemeConstantOverride("separation", 9); body.AddChild(equipped);
        for (int i = -1; i < RunState.MaxGongfaSlots; i++) { int captured = i; Button b = UiFactory.Button("", 460); b.CustomMinimumSize = new Vector2(460, 62); b.Pressed += () => SelectSlot(captured); equipped.AddChild(b); _slots.Add(b); }
        VBoxContainer choices = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill }; body.AddChild(choices);
        _hint = UiFactory.Label("选择左侧功法位，再从已获得功法中选择。", 16); choices.AddChild(_hint);
        _list = new ItemList { SizeFlagsVertical = SizeFlags.ExpandFill }; _list.AddThemeFontSizeOverride("font_size", 16); _list.ItemActivated += Equip; choices.AddChild(_list);
        HBoxContainer actions = new(); actions.AddThemeConstantOverride("separation", 10); page.AddChild(actions);
        Button clear = UiFactory.Button("卸下当前功法"); clear.Pressed += Remove; actions.AddChild(clear);
        Button back = UiFactory.Button("保存并返回江湖"); back.Pressed += Back; actions.AddChild(back);
        RefreshSlots(); SelectSlot(-1);
    }

    private void SelectSlot(int slot)
    {
        _slot = slot; _visible.Clear(); _list.Clear();
        IEnumerable<JsonObject> candidates = _catalog.Where(g => RunState.AcquiredGongfaNames.Contains(Get(g, "name")) && (slot < 0 ? Get(g, "type") == "内功" : Get(g, "type") != "内功"));
        foreach (JsonObject g in candidates) { _visible.Add(g); _list.AddItem($"{Get(g, "name")}　{Get(g, "grade")} · {Get(g, "type")} · 占{Cost(g)}格"); }
        _hint.Text = slot < 0 ? "正在选择主运内功" : $"正在配置功法位 {slot + 1}　·　双击右侧条目装备";
    }

    private void Equip(long index)
    {
        if (index < 0 || index >= _visible.Count) return; JsonObject selected = _visible[(int)index]; string name = Get(selected, "name");
        if (_slot < 0) RunState.MainNeigongName = name;
        else
        {
            if (RunState.EquippedGongfaNames.Where((_, i) => i != _slot).Contains(name)) { _hint.Text = "同一功法不能重复装备。"; return; }
            int used = RunState.EquippedGongfaNames.Where((_, i) => i != _slot).Sum(n => Cost(Find(n))) + Cost(selected);
            if (used > RunState.MaxGridCapacity) { _hint.Text = $"需要 {used} 格，超过 12 格上限。"; return; }
            RunState.EquippedGongfaNames[_slot] = name;
        }
        RefreshSlots();
    }

    private void Remove() { if (_slot >= 0) RunState.EquippedGongfaNames[_slot] = null; RefreshSlots(); }
    private void RefreshSlots()
    {
        _slots[0].Text = $"主运内功　{RunState.MainNeigongName}";
        for (int i = 0; i < RunState.MaxGongfaSlots; i++) { JsonObject? g = Find(RunState.EquippedGongfaNames[i]); _slots[i + 1].Text = g is null ? $"功法位 {i + 1}　＋" : $"功法位 {i + 1}　{Get(g, "name")}　{Get(g, "type")} · 占{Cost(g)}格"; }
    }
    private JsonObject? Find(string? name) => _catalog.FirstOrDefault(g => Get(g, "name") == name);
    private static int Cost(JsonObject? g) => g is not null && int.TryParse(Get(g, "gridSize"), out int n) ? System.Math.Max(1, n) : 0;
    private static string Get(JsonObject g, string k) => g[k]?.ToString() ?? "";
    private void Back() => GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
}
