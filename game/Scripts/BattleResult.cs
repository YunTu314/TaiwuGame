using Godot;
using System.Linq;

namespace TaiwuGame;

public partial class BattleResult : Control
{
    private VBoxContainer _records = null!;
    public override void _Ready()
    {
        VBoxContainer page = UiFactory.Page(this, RunState.BattleResultTitle, "独立战斗结算页");
        Label description = UiFactory.Label(RunState.BattleResultDescription, 18); page.AddChild(description);
        Button toggle = UiFactory.Button("查看战绩"); page.AddChild(toggle);
        _records = new VBoxContainer { Visible = false, SizeFlagsVertical = SizeFlags.ExpandFill }; _records.AddThemeConstantOverride("separation", 8); page.AddChild(_records);
        _records.AddChild(UiFactory.Label("功法　　　　　　　　　施展　　伤害　　防御　　闪避", 16, new Color(0.91f, 0.76f, 0.43f)));
        foreach (var pair in RunState.LastBattleRecords.OrderByDescending(p => p.Value.Damage))
            _records.AddChild(UiFactory.Label($"{pair.Key,-18}　{pair.Value.Casts,3}　　{pair.Value.Damage,5:0}　　{pair.Value.Defense,5:0}　　{pair.Value.Dodges,3}", 16));
        toggle.Pressed += () => { _records.Visible = !_records.Visible; toggle.Text = _records.Visible ? "收起战绩" : "查看战绩"; };
        Button confirm = UiFactory.Button("确认结算 · 进入下月", 240); confirm.Pressed += Confirm; page.AddChild(confirm);
    }
    private void Confirm() { RunState.AdvanceMonth(); RunState.SaveMonthly(); GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn"); }
}
