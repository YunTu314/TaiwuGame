using Godot;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class Shop : Control
{
    private readonly List<JsonObject> _wares = new();
    private Label _message = null!;

    public override void _Ready()
    {
        VBoxContainer page = UiFactory.Page(this, "云 游 武 商", "复杂事件 · 商店页面　任选一册武学后结束本月");
        _message = UiFactory.Label("商人展开箱笼，其中三册残篇尚可辨认。", 17, new Color(0.72f, 0.7f, 0.62f)); page.AddChild(_message);
        HBoxContainer cards = new() { SizeFlagsVertical = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center }; cards.AddThemeConstantOverride("separation", 18); page.AddChild(cards);
        JsonArray entries = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/gongfa.json"))?["entries"]?.AsArray() ?? new();
        _wares.AddRange(entries.OfType<JsonObject>().Where(g => !RunState.AcquiredGongfaNames.Contains(Get(g, "name"))).Take(3));
        foreach (JsonObject ware in _wares)
        {
            Button card = UiFactory.Button($"{Get(ware, "name")}\n\n{Get(ware, "grade")} · {Get(ware, "type")}\n{Get(ware, "sectName")} · {Get(ware, "element")}\n\n获得此功法", 290);
            card.CustomMinimumSize = new Vector2(290, 260); card.Pressed += () => Buy(ware); cards.AddChild(card);
        }
        Button leave = UiFactory.Button("空手离开"); leave.Pressed += EndMonth; page.AddChild(leave);
    }

    private void Buy(JsonObject ware)
    {
        string name = Get(ware, "name"); RunState.AcquiredGongfaNames.Add(name);
        if (Get(ware, "type") == "内功") RunState.LearnedNeigongNames.Add(name);
        _message.Text = $"你获得了《{name}》，今后可在运功配置页面装备。";
        EndMonth();
    }
    private void EndMonth() { RunState.AdvanceMonth(); RunState.SaveMonthly(); GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn"); }
    private static string Get(JsonObject o, string k) => o[k]?.ToString() ?? "";
}
