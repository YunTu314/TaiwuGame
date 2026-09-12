using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class AutoBattle : Control
{
    private const float BasePlayerMaxHealth = 300.0f;
    private const float EnemyMaxHealth = 420.0f;
    private const float InnerCycleSeconds = 3.0f;

    private sealed class SkillRuntime
    {
        public required JsonObject Data { get; init; }
        public required ProgressBar ProgressBar { get; init; }
        public required Label StatusLabel { get; init; }
        public required double Cooldown { get; init; }
        public required int QiCost { get; init; }
        public bool Passive { get; init; }
        public double Progress { get; set; }
    }

    private readonly List<JsonObject> _catalog = new();
    private readonly List<SkillRuntime> _skills = new();

    private ProgressBar _playerHealthBar = null!;
    private ProgressBar _enemyHealthBar = null!;
    private ProgressBar _qiBar = null!;
    private ProgressBar _combatQiBar = null!;
    private ProgressBar _innerProgress = null!;
    private ProgressBar _enemyAttackProgress = null!;
    private Label _playerHealthText = null!;
    private Label _enemyHealthText = null!;
    private Label _qiLabel = null!;
    private Label _combatQiLabel = null!;
    private Label _disorderLabel = null!;
    private Label _shieldLabel = null!;
    private Label _innerStatus = null!;
    private Label _enemyIntent = null!;
    private VBoxContainer _skillList = null!;
    private RichTextLabel _battleLog = null!;
    private PanelContainer _resultPanel = null!;
    private Label _resultTitle = null!;
    private Label _resultDescription = null!;

    private float _playerMaxHealth;
    private float _playerHealth;
    private float _enemyHealth = EnemyMaxHealth;
    private float _shield;
    private double _innerCycle;
    private double _enemyCycle;
    private int _innerPower;
    private float _combatQi;
    private float _disorder;
    private int _dodgeCharges;
    private float _passiveDamageReduction;
    private bool _battleEnded;

    public override void _Ready()
    {
        BindNodes();
        LoadCatalog();
        InitializeFallbackLoadout();
        BuildLoadout();
        ConnectSignals();
        _playerMaxHealth = BasePlayerMaxHealth;
        _playerHealth = _playerMaxHealth;
        _shield = 0;
        _innerPower = RunState.InnerPowerCapacity;
        _combatQi = RunState.BaseCombatQi;
        _disorder = 0;
        GetNode<Label>("RuntimePanel/Runtime/RuntimeHeader/ShieldHeader").Text = $"真气：摧破 {RunState.AttackQi}　轻灵 {RunState.AgilityQi}　护体 {RunState.DefenseQi}　奇窍 {RunState.TrickQi}";
        UpdateHud();
        RunState.LastBattleRecords.Clear();
        AddLog($"[color=#e1c478]战斗开始。[/color]战内内力 {_combatQi:0}，储备内力 {_innerPower}。", true);
    }

    public override void _Process(double delta)
    {
        if (_battleEnded)
        {
            return;
        }

        UpdateInnerCycle(delta);
        UpdateCombatQi(delta);
        UpdateSkills(delta);
        UpdateEnemyAttack(delta);
        UpdateHud();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            ReturnToJourney();
        }
    }

    private void BindNodes()
    {
        _playerHealthBar = GetNode<ProgressBar>("%PlayerHealth");
        _enemyHealthBar = GetNode<ProgressBar>("%EnemyHealth");
        _qiBar = GetNode<ProgressBar>("%QiBar");
        _combatQiBar = GetNode<ProgressBar>("%CombatQiBar");
        _innerProgress = GetNode<ProgressBar>("%InnerProgress");
        _enemyAttackProgress = GetNode<ProgressBar>("%EnemyAttackProgress");
        _playerHealthText = GetNode<Label>("%PlayerHealthText");
        _enemyHealthText = GetNode<Label>("%EnemyHealthText");
        _qiLabel = GetNode<Label>("%QiLabel");
        _combatQiLabel = GetNode<Label>("%CombatQiLabel");
        _disorderLabel = GetNode<Label>("%DisorderLabel");
        _shieldLabel = GetNode<Label>("%ShieldLabel");
        _innerStatus = GetNode<Label>("%InnerStatus");
        _enemyIntent = GetNode<Label>("%EnemyIntent");
        _skillList = GetNode<VBoxContainer>("%SkillList");
        _battleLog = GetNode<RichTextLabel>("%BattleLog");
        _resultPanel = GetNode<PanelContainer>("%ResultPanel");
        _resultTitle = GetNode<Label>("%ResultTitle");
        _resultDescription = GetNode<Label>("%ResultDescription");
    }

    private void ConnectSignals()
    {
        GetNode<Button>("%ExitBattleButton").Pressed += ReturnToJourney;
        GetNode<Button>("%ReturnButton").Pressed += ReturnToJourney;
        GetNode<Button>("%RetryButton").Pressed += () =>
            GetTree().ReloadCurrentScene();
    }

    private void LoadCatalog()
    {
        try
        {
            string json = Godot.FileAccess.GetFileAsString("res://Data/gongfa.json");
            JsonArray entries = JsonNode.Parse(json)?["entries"]?.AsArray() ?? new JsonArray();
            _catalog.AddRange(entries.OfType<JsonObject>());
        }
        catch (Exception exception)
        {
            GD.PushError($"战斗功法数据读取失败：{exception.Message}");
        }
    }

    private void BuildLoadout()
    {
        JsonObject? main = FindGongfa(RunState.MainNeigongName)
            ?? _catalog.FirstOrDefault(gongfa => Get(gongfa, "type") == "内功");
        if (main is not null)
        {
            RunState.InnerPowerElement = Get(main, "element", "混元");
        }
        GetNode<Label>("%InnerName").Text = main is null
            ? "无主运内功"
            : $"☯ {Get(main, "name")} · {Get(main, "element")}";

        foreach (string? name in RunState.EquippedGongfaNames)
        {
            JsonObject? gongfa = FindGongfa(name);
            if (gongfa is null)
            {
                continue;
            }

            CreateSkillRow(gongfa);
        }

        if (_skills.Count == 0)
        {
            Label empty = new()
            {
                Text = "未装备主动功法，只能依靠基础拳脚迎敌。",
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            empty.AddThemeColorOverride("font_color", new Color(0.72f, 0.57f, 0.46f));
            _skillList.AddChild(empty);
        }
    }

    private void InitializeFallbackLoadout()
    {
        if (RunState.LoadoutInitialized || _catalog.Count == 0)
        {
            return;
        }

        JsonObject? main = _catalog.FirstOrDefault(gongfa =>
            Get(gongfa, "sectId") == "shaolin" &&
            Get(gongfa, "type") == "内功" &&
            Get(gongfa, "grade") == "九品")
            ?? _catalog.FirstOrDefault(gongfa => Get(gongfa, "type") == "内功");
        if (main is null)
        {
            return;
        }

        RunState.MainNeigongName = Get(main, "name");
        RunState.AcquiredGongfaNames.Add(RunState.MainNeigongName);
        RunState.LearnedNeigongNames.Add(RunState.MainNeigongName);
        string sectId = Get(main, "sectId");
        List<JsonObject> defaults = _catalog
            .Where(gongfa =>
                Get(gongfa, "sectId") == sectId &&
                Get(gongfa, "grade") == "九品" &&
                Get(gongfa, "type") != "内功")
            .OrderBy(gongfa => Get(gongfa, "type") == "身法" ? 1 : Get(gongfa, "type").StartsWith("绝技") ? 2 : 0)
            .Take(5)
            .ToList();
        for (int index = 0; index < defaults.Count; index++)
        {
            RunState.EquippedGongfaNames[index] = Get(defaults[index], "name");
            RunState.AcquiredGongfaNames.Add(Get(defaults[index], "name"));
        }

        RunState.LoadoutInitialized = true;
    }

    private void CreateSkillRow(JsonObject gongfa)
    {
        string type = Get(gongfa, "type");
        bool passive = type == "绝技·奇窍";
        int qiCost = QiCostFor(type);
        double cooldown = CooldownFor(gongfa) * Math.Max(0.25, 1.0 - RunState.AgilityQi / 100.0);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 10);
        _skillList.AddChild(row);

        Label name = new()
        {
            Text = $"{Get(gongfa, "name")}\n{Get(gongfa, "grade")} · {type} · {qiCost} 内力",
            CustomMinimumSize = new Vector2(218, 48),
            VerticalAlignment = VerticalAlignment.Center,
        };
        name.AddThemeColorOverride("font_color", TypeColor(type));
        name.AddThemeFontSizeOverride("font_size", 14);
        row.AddChild(name);

        ProgressBar progress = new()
        {
            MinValue = 0,
            MaxValue = 100,
            Value = passive ? 100 : 0,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(310, 24),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        progress.AddThemeStyleboxOverride("background", MakeBarStyle(new Color(0.04f, 0.045f, 0.048f), 5));
        progress.AddThemeStyleboxOverride("fill", MakeBarStyle(TypeColor(type), 5));
        row.AddChild(progress);

        Label status = new()
        {
            Text = passive ? "被动生效" : $"运转 {cooldown:0.0} 秒",
            CustomMinimumSize = new Vector2(118, 0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        status.AddThemeColorOverride("font_color", new Color(0.7f, 0.7f, 0.66f));
        status.AddThemeFontSizeOverride("font_size", 13);
        row.AddChild(status);

        SkillRuntime runtime = new()
        {
            Data = gongfa,
            ProgressBar = progress,
            StatusLabel = status,
            Cooldown = cooldown,
            QiCost = qiCost,
            Passive = passive,
        };
        _skills.Add(runtime);

        if (passive)
        {
            _passiveDamageReduction = Math.Min(0.35f, _passiveDamageReduction + 0.08f);
        }
    }

    private void UpdateInnerCycle(double delta)
    {
        _innerCycle += delta / InnerCycleSeconds;
        if (_innerCycle < 1.0)
        {
            return;
        }

        _innerCycle -= 1.0;
        float before = _combatQi;
        if (_disorder < 100)
        {
            _combatQi = Math.Min(RunState.BaseCombatQi * 3, _combatQi + 18);
        }
        int gained = (int)(_combatQi - before);
        _innerStatus.Text = gained > 0 ? $"周天完成 · 战内真气 +{gained}" : "周天完成 · 真气已满或滞阻";
        AddLog(gained > 0
            ? $"主运内功完成周天，战内真气增长 [color=#65d8d0]{gained}[/color]。"
            : "主运内功完成周天，但真气无法继续增长。", false);
    }

    private void UpdateCombatQi(double delta)
    {
        if (_disorder >= 100) return;
        _combatQi = Math.Min(RunState.BaseCombatQi * 3, _combatQi + (float)delta * 2.5f);
    }

    private void UpdateSkills(double delta)
    {
        foreach (SkillRuntime skill in _skills)
        {
            if (skill.Passive)
            {
                continue;
            }

            if (skill.Progress < 1.0)
            {
                skill.Progress = Math.Min(1.0, skill.Progress + delta / skill.Cooldown);
                skill.StatusLabel.Text = $"运转 {skill.Progress * 100:0}%";
            }

            skill.ProgressBar.Value = skill.Progress * 100.0;
            if (skill.Progress < 1.0)
            {
                continue;
            }

            if (_combatQi + _innerPower < skill.QiCost)
            {
                skill.StatusLabel.Text = $"等待内力 {skill.QiCost}";
                skill.StatusLabel.Modulate = new Color(1.0f, 0.7f, 0.34f);
                continue;
            }

            SpendInnerPower(skill.QiCost);
            CastSkill(skill);
            skill.Progress = 0;
            skill.ProgressBar.Value = 0;
            skill.StatusLabel.Text = "重新运转";
            skill.StatusLabel.Modulate = Colors.White;
            if (_battleEnded)
            {
                break;
            }
        }
    }

    private void CastSkill(SkillRuntime skill)
    {
        string name = Get(skill.Data, "name");
        string type = Get(skill.Data, "type");
        RunState.BattleRecord record = RecordFor(name);
        record.Casts++;
        string element = Get(skill.Data, "element", "混元");
        float affinity = ElementAffinity(RunState.InnerPowerElement, element);
        if (affinity < 1.0f)
        {
            _disorder = Math.Min(100, _disorder + 12);
            AddLog($"{RunState.InnerPowerElement}内力运转{element}功法发生冲克，内息紊乱上升。", false);
        }
        if (type == "身法")
        {
            _dodgeCharges = Math.Min(2, _dodgeCharges + 1);
            record.Dodges++;
            foreach (SkillRuntime other in _skills.Where(other => other != skill && !other.Passive))
            {
                other.Progress = Math.Min(1.0, other.Progress + 1.0 / other.Cooldown);
                other.ProgressBar.Value = other.Progress * 100.0;
            }
            AddLog($"[color=#66cfe3]{name}[/color]施展完成：获得一次闪避准备，其他主动功法剩余运转时间 -1 秒。", true);
            return;
        }

        if (type == "绝技·护体")
        {
            float guard = (26 + GradePower(Get(skill.Data, "grade"))) * (1.0f + RunState.DefenseQi / 100.0f);
            _shield = Math.Min(120, _shield + guard);
            record.Defense += guard;
            AddLog($"[color=#e58c79]{name}[/color]施展完成，获得 {guard:0} 点护体。", true);
            return;
        }

        float battleQiBonus = 1.0f + Math.Max(0, _combatQi - RunState.BaseCombatQi) / RunState.BaseCombatQi * 0.25f;
        float damage = (10 + GradePower(Get(skill.Data, "grade")) * 1.7f) * affinity * battleQiBonus * (1.0f + RunState.AttackQi / 100.0f);
        _enemyHealth = Math.Max(0, _enemyHealth - damage);
        record.Damage += damage;
        AddLog($"[color=#edc465]{name}[/color]命中邪祟，造成 [color=#ff7868]{damage:0} 点伤害[/color]。", true);
        if (_enemyHealth <= 0)
        {
            FinishBattle(true);
        }
    }

    private void UpdateEnemyAttack(double delta)
    {
        _enemyCycle += delta / 2.6;
        if (_enemyCycle < 1.0)
        {
            return;
        }

        _enemyCycle -= 1.0;
        if (_dodgeCharges > 0)
        {
            _dodgeCharges--;
            AddLog("邪祟扑击落空，轻灵功法令你避开了这一击。", false);
            return;
        }

        float incoming = 20.0f * (1.0f - _passiveDamageReduction);
        float absorbed = Math.Min(_shield, incoming);
        _shield -= absorbed;
        float damage = incoming - absorbed;
        _playerHealth = Math.Max(0, _playerHealth - damage);
        AddLog(absorbed > 0
            ? $"邪祟发动扑击，护体抵挡 {absorbed:0} 点，你受到 [color=#ff7868]{damage:0} 点伤害[/color]。"
            : $"邪祟发动扑击，你受到 [color=#ff7868]{damage:0} 点伤害[/color]。", false);
        if (_playerHealth <= 0)
        {
            FinishBattle(false);
        }
    }

    private void UpdateHud()
    {
        _playerHealthBar.Value = _playerHealth / _playerMaxHealth * 100.0f;
        _enemyHealthBar.Value = _enemyHealth / EnemyMaxHealth * 100.0f;
        _qiBar.Value = _innerPower / (float)Math.Max(1, RunState.InnerPowerCapacity) * 100.0f;
        _combatQiBar.Value = _combatQi / (RunState.BaseCombatQi * 3.0f) * 100.0f;
        _innerProgress.Value = _innerCycle * 100.0;
        _enemyAttackProgress.Value = _enemyCycle * 100.0;
        _playerHealthText.Text = $"{_playerHealth:0} / {_playerMaxHealth:0}";
        _enemyHealthText.Text = $"{_enemyHealth:0} / {EnemyMaxHealth:0}";
        _qiLabel.Text = $"储备内力 {_innerPower} / {RunState.InnerPowerCapacity}";
        _combatQiLabel.Text = $"战内内力 {_combatQi:0} / {RunState.BaseCombatQi * 3}";
        _disorderLabel.Text = _disorder >= 100 ? "内息紊乱 100 · 滞阻" : $"内息紊乱 {_disorder:0}";
        _shieldLabel.Text = $"护体 {_shield:0}　闪避准备 {_dodgeCharges}";
        _enemyIntent.Text = $"邪祟扑击 {_enemyCycle * 100:0}%";
    }

    private void FinishBattle(bool victory)
    {
        if (_battleEnded)
        {
            return;
        }

        _battleEnded = true;
        RunState.BattleResultTitle = victory ? "荡 平 邪 祟" : "力 竭 战 败";
        RunState.BattleResultDescription = victory
            ? "功法循环已完成一次实战验证。月份向前推进。"
            : "测试战败。正式规则中将按照闯荡年数扣除行走令筹。";
        GetTree().ChangeSceneToFile("res://Scenes/BattleResult.tscn");
    }

    private static RunState.BattleRecord RecordFor(string name)
    {
        if (!RunState.LastBattleRecords.TryGetValue(name, out RunState.BattleRecord? record))
        {
            record = new RunState.BattleRecord(); RunState.LastBattleRecords[name] = record;
        }
        return record;
    }

    private void AddLog(string message, bool important)
    {
        string prefix = important ? "[color=#d7bd83]◆[/color] " : "[color=#676d6b]·[/color] ";
        _battleLog.AppendText(prefix + message + "\n");
        if (_battleLog.GetLineCount() > 12)
        {
            _battleLog.ScrollToLine(_battleLog.GetLineCount() - 8);
        }
    }

    private JsonObject? FindGongfa(string? name)
    {
        return string.IsNullOrEmpty(name)
            ? null
            : _catalog.FirstOrDefault(gongfa => Get(gongfa, "name") == name);
    }

    private static int QiCostFor(string type)
    {
        if (type == "身法") return 12;
        if (type == "绝技·奇窍") return 0;
        if (type == "绝技·护体") return 18;
        return 20;
    }

    private void SpendInnerPower(int amount)
    {
        float fromCombat = Math.Min(_combatQi, amount);
        _combatQi -= fromCombat;
        int fromReserve = Math.Max(0, amount - (int)fromCombat);
        if (fromReserve > 0)
        {
            _innerPower = Math.Max(0, _innerPower - fromReserve);
            AddLog($"战内内力不足，额外消耗 [color=#e6a35f]{fromReserve} 点储备内力[/color]。", false);
        }
    }

    private static float ElementAffinity(string innerElement, string skillElement)
    {
        if (innerElement == skillElement || innerElement == "混元" || skillElement == "混元") return 1.15f;
        bool clash = (innerElement == "玄阴" && skillElement == "纯阳") ||
                     (innerElement == "纯阳" && skillElement == "玄阴") ||
                     (innerElement == "归元" && skillElement != "归元");
        return clash ? 0.72f : 0.92f;
    }

    private static double CooldownFor(JsonObject gongfa)
    {
        if (double.TryParse(Get(gongfa, "castTime"), out double castTime) && castTime > 0)
        {
            return Math.Clamp(castTime, 1.8, 8.0);
        }

        return Get(gongfa, "type") == "绝技·护体" ? 6.0 : 4.5;
    }

    private static int GradePower(string grade)
    {
        string[] grades = { "九品", "八品", "七品", "六品", "五品", "四品", "三品", "二品", "一品" };
        int index = Array.IndexOf(grades, grade);
        return index < 0 ? 4 : index + 4;
    }

    private static Color TypeColor(string type)
    {
        if (type == "身法") return new Color(0.34f, 0.8f, 0.9f);
        if (type == "绝技·护体") return new Color(0.91f, 0.51f, 0.45f);
        if (type == "绝技·奇窍") return new Color(0.72f, 0.48f, 0.86f);
        return new Color(0.91f, 0.73f, 0.33f);
    }

    private static StyleBoxFlat MakeBarStyle(Color color, int radius)
    {
        return new StyleBoxFlat
        {
            BgColor = color,
            CornerRadiusTopLeft = radius,
            CornerRadiusTopRight = radius,
            CornerRadiusBottomLeft = radius,
            CornerRadiusBottomRight = radius,
        };
    }

    private static string Get(JsonObject entry, string key, string fallback = "")
    {
        string? value = entry[key]?.ToString();
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private void ReturnToJourney()
    {
        GetTree().ChangeSceneToFile("res://Scenes/GameBoard.tscn");
    }
}
