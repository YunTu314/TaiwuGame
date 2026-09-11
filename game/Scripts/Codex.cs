using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class Codex : Control
{
    private readonly Dictionary<string, Button> _categoryButtons = new();
    private readonly List<JsonObject> _visibleEntries = new();

    private JsonArray _sects = new();
    private JsonArray _gongfa = new();
    private JsonArray _craftTypes = new();
    private JsonArray _craftBooks = new();
    private JsonArray _items = new();

    private ItemList _entryList = null!;
    private RichTextLabel _details = null!;
    private LineEdit _searchBox = null!;
    private Label _countLabel = null!;
    private Label _sectionTitle = null!;
    private string _category = "sects";

    public override void _Ready()
    {
        _entryList = GetNode<ItemList>("%EntryList");
        _details = GetNode<RichTextLabel>("%Details");
        _searchBox = GetNode<LineEdit>("%SearchBox");
        _countLabel = GetNode<Label>("%CountLabel");
        _sectionTitle = GetNode<Label>("%SectionTitle");

        _sects = LoadArray("res://Data/sects.json", "entries");
        _gongfa = LoadArray("res://Data/gongfa.json", "entries");
        _items = LoadArray("res://Data/items.json", "entries");
        JsonObject crafts = LoadRoot("res://Data/crafts.json");
        _craftTypes = crafts["types"]?.AsArray() ?? new JsonArray();
        _craftBooks = crafts["books"]?.AsArray() ?? new JsonArray();

        _categoryButtons["sects"] = GetNode<Button>("%SectsButton");
        _categoryButtons["gongfa"] = GetNode<Button>("%GongfaButton");
        _categoryButtons["crafts"] = GetNode<Button>("%CraftsButton");
        _categoryButtons["items"] = GetNode<Button>("%ItemsButton");

        foreach ((string key, Button button) in _categoryButtons)
        {
            string capturedKey = key;
            button.Pressed += () => SetCategory(capturedKey);
        }

        GetNode<Button>("%BackButton").Pressed += ReturnToPrevious;
        _searchBox.TextChanged += _ => RefreshList();
        _entryList.ItemSelected += ShowSelectedEntry;

        SetCategory("sects");
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_cancel"))
        {
            ReturnToPrevious();
        }
    }

    private static JsonObject LoadRoot(string path)
    {
        string json = Godot.FileAccess.GetFileAsString(path);
        if (string.IsNullOrWhiteSpace(json))
        {
            GD.PushError($"图鉴数据读取失败：{path}");
            return new JsonObject();
        }

        try
        {
            return JsonNode.Parse(json)?.AsObject() ?? new JsonObject();
        }
        catch (Exception exception)
        {
            GD.PushError($"图鉴数据解析失败：{path}\n{exception.Message}");
            return new JsonObject();
        }
    }

    private static JsonArray LoadArray(string path, string property)
    {
        JsonObject root = LoadRoot(path);
        return root[property]?.AsArray() ?? new JsonArray();
    }

    private void SetCategory(string category)
    {
        _category = category;
        _searchBox.Text = string.Empty;

        foreach ((string key, Button button) in _categoryButtons)
        {
            button.Disabled = key == category;
        }

        _sectionTitle.Text = category switch
        {
            "sects" => "门派图鉴",
            "gongfa" => "功法图鉴",
            "crafts" => "技艺图鉴",
            "items" => "物品图鉴",
            _ => "江湖图鉴",
        };

        RefreshList();
    }

    private void RefreshList()
    {
        _entryList.Clear();
        _visibleEntries.Clear();

        string query = _searchBox.Text.Trim();
        IEnumerable<JsonObject> source = GetSourceEntries();
        foreach (JsonObject entry in source)
        {
            string searchable = GetSearchableText(entry);
            if (!string.IsNullOrEmpty(query) &&
                !searchable.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            {
                continue;
            }

            _visibleEntries.Add(entry);
            _entryList.AddItem(GetListTitle(entry));
        }

        int total = GetSourceEntries().Count();
        _countLabel.Text = string.IsNullOrEmpty(query)
            ? $"收录 {_visibleEntries.Count} 条"
            : $"找到 {_visibleEntries.Count} / {total} 条";

        if (_visibleEntries.Count > 0)
        {
            _entryList.Select(0);
            ShowSelectedEntry(0);
        }
        else
        {
            _details.Text = "[center][color=#b9ad96]没有找到相符的江湖记录。[/color][/center]";
        }
    }

    private IEnumerable<JsonObject> GetSourceEntries()
    {
        JsonArray array = _category switch
        {
            "sects" => _sects,
            "gongfa" => _gongfa,
            "crafts" => _craftTypes,
            "items" => _items,
            _ => new JsonArray(),
        };

        return array.OfType<JsonObject>();
    }

    private string GetSearchableText(JsonObject entry)
    {
        return _category switch
        {
            "sects" => $"{Get(entry, "name")} {Get(entry, "alignment")} {Get(entry, "location")} {Get(entry, "stance")}",
            "gongfa" => $"{Get(entry, "name")} {Get(entry, "sectName")} {Get(entry, "type")} {Get(entry, "grade")} {Get(entry, "element")}",
            "crafts" => $"{Get(entry, "name")} {string.Join(' ', BooksForCraft(Get(entry, "name")).Select(book => Get(book, "name")))}",
            "items" => $"{Get(entry, "name")} {Get(entry, "subCategory")} {Get(entry, "description")} {Get(entry, "materialType")}",
            _ => Get(entry, "name"),
        };
    }

    private string GetListTitle(JsonObject entry)
    {
        return _category switch
        {
            "sects" => $"{Get(entry, "name")}  ·  {Get(entry, "alignment")}",
            "gongfa" => $"{Get(entry, "name")}  ·  {Get(entry, "grade")} {Get(entry, "type")}",
            "crafts" => $"{Get(entry, "name")}  ·  典籍 {BooksForCraft(Get(entry, "name")).Count} 册",
            "items" => $"{Get(entry, "name")}  ·  {ToGrade(Get(entry, "grade"))}{Get(entry, "subCategory")}",
            _ => Get(entry, "name"),
        };
    }

    private void ShowSelectedEntry(long index)
    {
        if (index < 0 || index >= _visibleEntries.Count)
        {
            return;
        }

        JsonObject entry = _visibleEntries[(int)index];
        _details.Text = _category switch
        {
            "sects" => FormatSect(entry),
            "gongfa" => FormatGongfa(entry),
            "crafts" => FormatCraft(entry),
            "items" => FormatItem(entry),
            _ => string.Empty,
        };
        _details.ScrollToLine(0);
    }

    private static string FormatSect(JsonObject entry)
    {
        StringBuilder text = Header(Get(entry, "name"), $"{Get(entry, "alignment")} · {Get(entry, "location")} · 五行 {Get(entry, "element")}");
        text.AppendLine(Escape(Get(entry, "story")));
        text.AppendLine();
        text.AppendLine(Section("门派风貌"));
        text.AppendLine(Pair("处世立场", Get(entry, "stance")));
        text.AppendLine(Pair("宿敌", Get(entry, "enemy")));
        text.AppendLine(Pair("亲近行为", Get(entry, "favorAction")));
        text.AppendLine(Pair("恩义效果", $"{Get(entry, "favorEffect")}（{Get(entry, "favorCost")}）"));
        text.AppendLine(Pair("周天运转", Get(entry, "zhouTian")));
        text.AppendLine(Pair("擅长技艺", Get(entry, "craftsText")));
        text.AppendLine();
        text.AppendLine(Section("人物资质"));
        text.AppendLine(FormatObject(entry["stats"] as JsonObject));
        text.AppendLine();
        text.AppendLine(Section("武学造诣"));
        text.AppendLine(FormatObject(entry["martialArts"] as JsonObject, skipEmpty: true));
        text.AppendLine();
        text.AppendLine(Section("技艺造诣"));
        text.Append(FormatObject(entry["crafts"] as JsonObject, skipEmpty: true));
        return text.ToString();
    }

    private static string FormatGongfa(JsonObject entry)
    {
        StringBuilder text = Header(Get(entry, "name"), $"{Get(entry, "grade")} {Get(entry, "type")} · {Get(entry, "sectName")} · {Get(entry, "element")}");
        if (entry["slots"] is JsonArray slots)
        {
            text.AppendLine(Pair("运功格", string.Join(" · ", slots.Select(value => value?.ToString() ?? string.Empty))));
        }

        text.AppendLine(Pair("格数", Get(entry, "gridSize")));
        text.AppendLine();
        text.AppendLine(Section("修习需求"));
        text.AppendLine(FormatObject(entry["requirements"] as JsonObject));
        text.AppendLine();
        text.AppendLine(Section("正练效果"));
        text.AppendLine(Escape(Get(entry, "normalEffect", "暂无记录")));
        text.AppendLine();
        text.AppendLine(Section("逆练效果"));
        text.Append(Escape(Get(entry, "reverseEffect", "暂无记录")));
        return text.ToString();
    }

    private string FormatCraft(JsonObject entry)
    {
        string craftName = Get(entry, "name");
        List<JsonObject> books = BooksForCraft(craftName);
        StringBuilder text = Header(craftName, $"生活技艺 · 收录典籍 {books.Count} 册");
        text.AppendLine("江湖技艺不只用于谋生，也会影响事件解法、奇遇收益与人物交往。");
        text.AppendLine();
        text.AppendLine(Section("传世典籍"));
        foreach (JsonObject book in books.OrderBy(book => ParseInt(Get(book, "grade"))))
        {
            text.AppendLine($"[color=#ead39b]◆ {Escape(Get(book, "name"))}[/color]    {Escape(Get(book, "grade"))}    买入 {Escape(Get(book, "buyPrice"))} / 售出 {Escape(Get(book, "sellPrice"))}");
        }

        return text.ToString();
    }

    private static string FormatItem(JsonObject entry)
    {
        string grade = ToGrade(Get(entry, "grade"));
        StringBuilder text = Header(Get(entry, "name"), $"{grade}{Get(entry, "subCategory")} · {Get(entry, "materialType", "江湖物品")}");
        text.AppendLine(Escape(Get(entry, "description", "暂无描述。")));
        text.AppendLine();
        text.AppendLine(Section("基础信息"));
        text.AppendLine(Pair("价值", Get(entry, "value")));
        text.AppendLine(Pair("参考售价", Get(entry, "price")));
        text.AppendLine(Pair("重量", Get(entry, "weight")));
        text.AppendLine(Pair("耐久", Get(entry, "durability")));

        AppendOptional(text, entry, "moves", "招式");
        AppendOptional(text, entry, "armorBreak", "破甲");
        AppendOptional(text, entry, "toughness", "坚韧");
        AppendOptional(text, entry, "pursuit", "追击");

        AppendArraySection(text, entry, "attackRange", "攻击范围");
        AppendTypedValues(text, entry, "attackAttributes", "攻势属性");
        AppendTypedValues(text, entry, "hitBonuses", "命中加成");
        AppendTypedValues(text, entry, "requirements", "使用需求");
        return text.ToString();
    }

    private List<JsonObject> BooksForCraft(string craftName)
    {
        return _craftBooks.OfType<JsonObject>()
            .Where(book => Get(book, "craft") == craftName)
            .ToList();
    }

    private static StringBuilder Header(string title, string subtitle)
    {
        StringBuilder text = new();
        text.AppendLine($"[font_size=34][color=#ecd79d]{Escape(title)}[/color][/font_size]");
        text.AppendLine($"[color=#aab5ad]{Escape(subtitle)}[/color]");
        text.AppendLine("[color=#786b50]━━━━━━━━━━━━━━━━━━━━━━━━━━━━[/color]");
        text.AppendLine();
        return text;
    }

    private static string Section(string title) => $"[font_size=20][color=#d9b866]{Escape(title)}[/color][/font_size]";

    private static string Pair(string label, string value) => $"[color=#a9a18f]{Escape(label)}[/color]　{Escape(value)}";

    private static string FormatObject(JsonObject? values, bool skipEmpty = false)
    {
        if (values is null)
        {
            return "暂无记录";
        }

        List<string> parts = new();
        foreach ((string key, JsonNode? valueNode) in values)
        {
            string value = valueNode?.ToString() ?? string.Empty;
            if (skipEmpty && (string.IsNullOrWhiteSpace(value) || value == "-"))
            {
                continue;
            }

            parts.Add($"{Escape(key)} {Escape(value)}");
        }

        return parts.Count == 0 ? "暂无记录" : string.Join("　　", parts);
    }

    private static void AppendOptional(StringBuilder text, JsonObject entry, string key, string label)
    {
        string value = Get(entry, key);
        if (!string.IsNullOrWhiteSpace(value))
        {
            text.AppendLine(Pair(label, value));
        }
    }

    private static void AppendArraySection(StringBuilder text, JsonObject entry, string key, string title)
    {
        if (entry[key] is not JsonArray values || values.Count == 0)
        {
            return;
        }

        text.AppendLine();
        text.AppendLine(Section(title));
        text.AppendLine(Escape(string.Join(" ～ ", values.Select(value => value?.ToString() ?? string.Empty))));
    }

    private static void AppendTypedValues(StringBuilder text, JsonObject entry, string key, string title)
    {
        if (entry[key] is not JsonArray values || values.Count == 0)
        {
            return;
        }

        text.AppendLine();
        text.AppendLine(Section(title));
        string formatted = string.Join("　　", values.OfType<JsonObject>()
            .Select(value => $"{Escape(Get(value, "type"))} {Escape(Get(value, "value"))}"));
        text.AppendLine(formatted);
    }

    private static string Get(JsonObject entry, string key, string fallback = "")
    {
        string? value = entry[key]?.ToString();
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string Escape(string value) => value.Replace("[", "［").Replace("]", "］");

    private static int ParseInt(string value) => int.TryParse(value, out int parsed) ? parsed : 99;

    private static string ToGrade(string rawGrade)
    {
        return rawGrade switch
        {
            "1" => "一品",
            "2" => "二品",
            "3" => "三品",
            "4" => "四品",
            "5" => "五品",
            "6" => "六品",
            "7" => "七品",
            "8" => "八品",
            "9" => "九品",
            _ => string.IsNullOrWhiteSpace(rawGrade) ? string.Empty : $"{rawGrade}品",
        };
    }

    private void ReturnToPrevious()
    {
        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}
