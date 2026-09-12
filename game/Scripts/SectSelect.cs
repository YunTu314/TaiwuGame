using Godot;
using System.Linq;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class SectSelect : Control
{
    public override void _Ready()
    {
        VBoxContainer page = UiFactory.Page(this, "择 门 而 行", "每次新开一局都需选择出身门派；门派决定初始九品功法与内力属性");
        ScrollContainer scroll = new() { SizeFlagsVertical = SizeFlags.ExpandFill }; page.AddChild(scroll);
        GridContainer grid = new() { Columns = 3, SizeFlagsHorizontal = SizeFlags.ExpandFill }; grid.AddThemeConstantOverride("h_separation", 12); grid.AddThemeConstantOverride("v_separation", 12); scroll.AddChild(grid);
        JsonArray sects = JsonNode.Parse(Godot.FileAccess.GetFileAsString("res://Data/sects.json"))?["entries"]?.AsArray() ?? new();
        foreach (JsonObject sect in sects.OfType<JsonObject>())
        {
            string id = sect["id"]?.ToString() ?? "shaolin"; string name = sect["name"]?.ToString() ?? id;
            string alignment = sect["alignment"]?.ToString() ?? "中立"; string element = sect["element"]?.ToString() ?? "混元";
            Button button = UiFactory.Button($"{name}\n{alignment} · {element}", 330); button.CustomMinimumSize = new Vector2(330, 74);
            button.Pressed += () => Choose(id, name); grid.AddChild(button);
        }
        Button back = UiFactory.Button("返回山门"); back.Pressed += () => GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn"); page.AddChild(back);
    }

    private void Choose(string id, string name)
    {
        RunState.SelectedSectId = id; RunState.SelectedSectName = name;
        GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
    }
}
