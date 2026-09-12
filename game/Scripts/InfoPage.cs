using Godot;

namespace TaiwuGame;

public partial class InfoPage : Control
{
    public override void _Ready()
    {
        (string title, string subtitle, string body) = RunState.InfoPageKind switch
        {
            "inventory" => ("行 囊 与 装 备", "独立页面骨架", "这里将管理兵器、防具、饰品、药物和其他旅途物资。\n\n下一步接入物品持有状态、装备槽、耐久与修理。"),
            "map" => ("江 湖 地 图", "独立页面骨架", "这里将展示所在地区、可前往地点、门派势力和事件线索。\n\n月度事件仍由江湖主界面负责选择。"),
            _ => ("人 物 状 态", $"{RunState.SelectedSectName} · 门派行走", $"气血　300 / 300\n已学内功　{RunState.LearnedNeigongCount} 门\n储备内力　{RunState.InnerPowerCapacity}\n已获得功法　{RunState.AcquiredGongfaNames.Count} 门\n行走令筹　20"),
        };
        VBoxContainer page = UiFactory.Page(this, title, subtitle);
        Label content = UiFactory.Label(body, 20); content.SizeFlagsVertical = SizeFlags.ExpandFill; content.VerticalAlignment = VerticalAlignment.Center; page.AddChild(content);
        Button back = UiFactory.Button("返回江湖"); back.Pressed += Back; page.AddChild(back);
    }
    public override void _UnhandledInput(InputEvent e) { if (e.IsActionPressed("ui_cancel")) Back(); }
    private void Back() => GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
}
