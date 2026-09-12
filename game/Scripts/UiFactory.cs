using Godot;

namespace TaiwuGame;

public static class UiFactory
{
    public static VBoxContainer Page(Control root, string title, string subtitle)
    {
        ColorRect background = new() { Color = new Color(0.018f, 0.022f, 0.024f), MouseFilter = Control.MouseFilterEnum.Ignore };
        background.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(background);
        MarginContainer margin = new();
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        margin.AddThemeConstantOverride("margin_left", 90); margin.AddThemeConstantOverride("margin_right", 90);
        margin.AddThemeConstantOverride("margin_top", 55); margin.AddThemeConstantOverride("margin_bottom", 55);
        root.AddChild(margin);
        VBoxContainer page = new(); page.AddThemeConstantOverride("separation", 14); margin.AddChild(page);
        Label heading = Label(title, 30, new Color(0.94f, 0.8f, 0.48f)); page.AddChild(heading);
        page.AddChild(Label(subtitle, 15, new Color(0.65f, 0.65f, 0.61f)));
        HSeparator line = new(); page.AddChild(line);
        return page;
    }

    public static Label Label(string text, int size = 16, Color? color = null)
    {
        Label label = new() { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color ?? new Color(0.86f, 0.84f, 0.76f));
        return label;
    }

    public static Button Button(string text, float width = 180)
    {
        Button button = new() { Text = text, CustomMinimumSize = new Vector2(width, 46), MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        button.AddThemeFontSizeOverride("font_size", 16);
        return button;
    }
}
