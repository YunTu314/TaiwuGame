using Godot;
using System.Threading.Tasks;

namespace TaiwuGame;

public partial class MainMenu : Control
{
    private TextureRect _background = null!;
    private VBoxContainer _menuContent = null!;
    private Button _startButton = null!;
    private Label _departureMessage = null!;
    private bool _isDeparting;

    public override void _Ready()
    {
        _background = GetNode<TextureRect>("%Background");
        _menuContent = GetNode<VBoxContainer>("%MenuContent");
        _startButton = GetNode<Button>("%StartButton");
        _departureMessage = GetNode<Label>("%DepartureMessage");

        _startButton.Pressed += BeginDeparture;
        Button continueButton = GetNode<Button>("%ContinueButton");
        continueButton.Disabled = !RunState.HasSave;
        continueButton.Pressed += ContinueRun;
        GetNode<Button>("%CodexButton").Pressed += OpenCodex;
        GetNode<Button>("%QuitButton").Pressed += () => GetTree().Quit();
        Resized += CenterBackgroundPivot;

        CenterBackgroundPivot();
        PlayOpeningAnimation();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            GetTree().Quit();
        }
    }

    private void CenterBackgroundPivot()
    {
        _background.PivotOffset = _background.Size / 2.0f;
    }

    private void PlayOpeningAnimation()
    {
        _background.Scale = Vector2.One * 1.015f;
        Tween backgroundTween = CreateTween().SetLoops();
        backgroundTween.SetTrans(Tween.TransitionType.Sine);
        backgroundTween.SetEase(Tween.EaseType.InOut);
        backgroundTween.TweenProperty(_background, "scale", Vector2.One * 1.035f, 12.0);
        backgroundTween.TweenProperty(_background, "scale", Vector2.One * 1.015f, 12.0);

        _menuContent.Modulate = new Color(1, 1, 1, 0);
        _menuContent.Position += new Vector2(0, 18);
        Tween menuTween = CreateTween().SetParallel();
        menuTween.SetTrans(Tween.TransitionType.Cubic);
        menuTween.SetEase(Tween.EaseType.Out);
        menuTween.TweenProperty(_menuContent, "modulate", Colors.White, 1.25);
        menuTween.TweenProperty(_menuContent, "position:y", _menuContent.Position.Y - 18, 1.25);
    }

    private async void BeginDeparture()
    {
        if (_isDeparting)
        {
            return;
        }

        _isDeparting = true;
        _startButton.Disabled = true;
        _startButton.Text = "整装待发";
        _departureMessage.Text = "山门渐远，江湖在前。";
        _departureMessage.Modulate = new Color(1, 1, 1, 0);

        Tween showMessage = CreateTween();
        showMessage.TweenProperty(_departureMessage, "modulate:a", 1.0f, 0.45);
        await ToSignal(showMessage, Tween.SignalName.Finished);
        await ToSignal(GetTree().CreateTimer(0.7), SceneTreeTimer.SignalName.Timeout);
        RunState.ResetForNewRun();
        GetTree().ChangeSceneToFile("res://Scenes/SectSelect.tscn");
    }

    private void OpenCodex()
    {
        RunState.CodexReturnScene = "res://Scenes/MainMenu.tscn";
        GetTree().ChangeSceneToFile("res://Scenes/Codex.tscn");
    }

    private void ContinueRun()
    {
        if (RunState.LoadMonthly()) GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
    }
}
