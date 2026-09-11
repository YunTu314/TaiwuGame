using Godot;

namespace TaiwuGame;

public partial class GameBoard : Control
{
    private static readonly string[] Months =
    {
        "正月", "二月", "三月", "四月", "五月", "六月",
        "七月", "八月", "九月", "十月", "冬月", "腊月",
    };

    private static readonly string[] EventResults =
    {
        "你遇见一位云游商人。他掀开箱笼，邀你以十五两银钱换取一门残缺武学。",
        "山路尽头传来不似人声的低语。你记下了这处异象，新的奇遇线索已加入旅程。",
        "你在瀑布旁吐纳静修。旧伤渐愈，下一场战斗开始时获得护体。",
    };

    private Label _dateLabel = null!;
    private Label _resultLabel = null!;
    private Button[] _eventButtons = null!;
    private int _year = 1;
    private int _month;
    private bool _resolving;

    public override void _Ready()
    {
        _dateLabel = GetNode<Label>("%DateLabel");
        _resultLabel = GetNode<Label>("%EventResult");
        _eventButtons = new[]
        {
            GetNode<Button>("%MerchantEvent"),
            GetNode<Button>("%MysteryEvent"),
            GetNode<Button>("%RestEvent"),
        };

        for (int index = 0; index < _eventButtons.Length; index++)
        {
            int capturedIndex = index;
            _eventButtons[index].Pressed += () => ResolveEncounter(capturedIndex);
        }

        GetNode<Button>("%CodexButton").Pressed += () =>
            GetTree().ChangeSceneToFile("res://Scenes/Codex.tscn");
        GetNode<Button>("%HomeButton").Pressed += ReturnToMainMenu;

        UpdateDate();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            ReturnToMainMenu();
        }
    }

    private async void ResolveEncounter(int eventIndex)
    {
        if (_resolving)
        {
            return;
        }

        _resolving = true;
        foreach (Button button in _eventButtons)
        {
            button.Disabled = true;
        }

        _resultLabel.Text = EventResults[eventIndex];
        _resultLabel.Modulate = new Color(1, 1, 1, 0);
        Tween messageTween = CreateTween();
        messageTween.TweenProperty(_resultLabel, "modulate:a", 1.0f, 0.3);
        await ToSignal(GetTree().CreateTimer(0.65), SceneTreeTimer.SignalName.Timeout);

        _month++;
        if (_month >= Months.Length)
        {
            _month = 0;
            _year++;
        }

        UpdateDate();
        foreach (Button button in _eventButtons)
        {
            button.Disabled = false;
        }

        _resolving = false;
    }

    private void UpdateDate()
    {
        _dateLabel.Text = $"初元{ToChineseNumber(_year)}年 · {Months[_month]}";
    }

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
