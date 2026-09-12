using Godot;

namespace TaiwuGame;

public partial class BattlePreparation : Control
{
    private HSlider _qiSlider = null!;
    private HSlider _ratioSlider = null!;
    private OptionButton _elementOption = null!;
    private Label _qiValue = null!;
    private Label _ratioValue = null!;
    private Label _summary = null!;
    private Button _diagnose = null!;
    private Button _medicine = null!;
    private Button _repair = null!;

    public override void _Ready()
    {
        _qiSlider = GetNode<HSlider>("%QiAllocation");
        _ratioSlider = GetNode<HSlider>("%InternalRatio");
        _elementOption = GetNode<OptionButton>("%ElementOption");
        _qiValue = GetNode<Label>("%QiValue");
        _ratioValue = GetNode<Label>("%RatioValue");
        _summary = GetNode<Label>("%PreparationSummary");
        _diagnose = GetNode<Button>("%DiagnoseButton");
        _medicine = GetNode<Button>("%MedicineButton");
        _repair = GetNode<Button>("%RepairButton");

        foreach (string element in new[] { "混元", "金刚", "紫霞", "玄阴", "纯阳", "归元" })
        {
            _elementOption.AddItem(element);
        }

        _qiSlider.Value = RunState.AttackQiPercent;
        _ratioSlider.Value = RunState.InternalRatioPercent;
        SelectElement(RunState.InnerPowerElement);
        _qiSlider.ValueChanged += value => { RunState.AttackQiPercent = (int)value; Refresh(); };
        _ratioSlider.ValueChanged += value => { RunState.InternalRatioPercent = (int)value; Refresh(); };
        _elementOption.ItemSelected += index => { RunState.InnerPowerElement = _elementOption.GetItemText((int)index); Refresh(); };
        _diagnose.Pressed += () => { RunState.Diagnosed = true; Refresh(); };
        _medicine.Pressed += () => { RunState.ConsumedMedicine = true; Refresh(); };
        _repair.Pressed += () => { RunState.RepairedEquipment = true; Refresh(); };
        GetNode<Button>("%AdjustLoadoutButton").Pressed += ReturnToJourney;
        GetNode<Button>("%CancelButton").Pressed += ReturnToJourney;
        GetNode<Button>("%StartBattleButton").Pressed += StartBattle;
        Refresh();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel")) ReturnToJourney();
    }

    private void Refresh()
    {
        int attack = RunState.AttackQiPercent;
        int defense = 100 - attack;
        int internalRatio = RunState.InternalRatioPercent;
        _qiValue.Text = $"摧破 {attack}%　护体 {defense}%";
        _ratioValue.Text = $"内功 {internalRatio}%　外功 {100 - internalRatio}%";
        _diagnose.Text = RunState.Diagnosed ? "✓ 已完成诊疗" : "进行诊疗";
        _medicine.Text = RunState.ConsumedMedicine ? "✓ 已服食丹药" : "服食丹药";
        _repair.Text = RunState.RepairedEquipment ? "✓ 装备已修理" : "修理装备";
        _summary.Text =
            $"已学内功 {RunState.LearnedNeigongCount} 门 × {RunState.InnerPowerPerNeigong} 内力\n" +
            $"开战内力储备　{RunState.InnerPowerCapacity} / {RunState.InnerPowerCapacity}（战内不可回复）\n" +
            $"基础真气　　　{RunState.BaseCombatQi}（战内上限 {RunState.BaseCombatQi * 3}）\n" +
            $"当前内力属性　{RunState.InnerPowerElement}\n" +
            $"主运内功　　　{(string.IsNullOrEmpty(RunState.MainNeigongName) ? "尚未配置" : RunState.MainNeigongName)}";
    }

    private void SelectElement(string element)
    {
        for (int index = 0; index < _elementOption.ItemCount; index++)
        {
            if (_elementOption.GetItemText(index) == element) { _elementOption.Select(index); return; }
        }
    }

    private void StartBattle() => GetTree().ChangeSceneToFile("res://Scenes/BattleTest.tscn");
    private void ReturnToJourney() => GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
}
