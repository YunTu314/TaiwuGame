using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;

namespace TaiwuGame;

public partial class Codex : Control
{
    private const int MaxRenderedCards = 360;

    private static readonly string[] CraftGrades =
    {
        "全部", "九品", "八品", "七品", "六品", "五品", "四品", "三品", "二品", "一品",
    };

    private readonly Dictionary<string, Button> _categoryButtons = new();
    private readonly Dictionary<string, Button> _alignmentButtons = new();
    private readonly List<JsonObject> _primaryEntries = new();

    private JsonArray _sects = new();
    private JsonArray _gongfaSects = new();
    private JsonArray _gongfaTypes = new();
    private JsonArray _gongfa = new();
    private readonly Dictionary<int, JsonObject> _gongfaWiki = new();
    private JsonArray _craftTypes = new();
    private JsonArray _craftBooks = new();
    private JsonArray _itemCategories = new();
    private JsonArray _items = new();

    private TextureRect _backdrop = null!;
    private Label _pageTitle = null!;
    private Label _pageSubtitle = null!;
    private ItemList _primaryList = null!;
    private Label _leftTitle = null!;
    private HBoxContainer _secondaryFilters = null!;
    private ScrollContainer _secondaryFilterScroll = null!;
    private LineEdit _searchBox = null!;
    private Label _resultSummary = null!;
    private ScrollContainer _cardScroll = null!;
    private GridContainer _cardGrid = null!;
    private PanelContainer _mainDetailsPanel = null!;
    private RichTextLabel _mainDetails = null!;
    private PanelContainer _detailsDrawer = null!;
    private RichTextLabel _drawerDetails = null!;
    private HBoxContainer _alignmentFilters = null!;

    private string _category = "sects";
    private string _alignment = "all";
    private string _secondaryFilter = "全部";
    private string _selectedPrimaryId = string.Empty;

    public override void _Ready()
    {
        BindNodes();
        LoadData();
        ConnectSignals();
        UpdateAlignmentLabels();
        SetCategory("sects");
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("ui_cancel"))
        {
            return;
        }

        if (_detailsDrawer.Visible)
        {
            _detailsDrawer.Visible = false;
        }
        else
        {
            ReturnToOrigin();
        }
    }

    private void BindNodes()
    {
        _backdrop = GetNode<TextureRect>("%Backdrop");
        _pageTitle = GetNode<Label>("%PageTitle");
        _pageSubtitle = GetNode<Label>("%PageSubtitle");
        _primaryList = GetNode<ItemList>("%PrimaryList");
        _leftTitle = GetNode<Label>("%LeftTitle");
        _secondaryFilters = GetNode<HBoxContainer>("%SecondaryFilters");
        _secondaryFilterScroll = GetNode<ScrollContainer>("%SecondaryFilterScroll");
        _searchBox = GetNode<LineEdit>("%SearchBox");
        _resultSummary = GetNode<Label>("%ResultSummary");
        _cardScroll = GetNode<ScrollContainer>("%CardScroll");
        _cardGrid = GetNode<GridContainer>("%CardGrid");
        _mainDetailsPanel = GetNode<PanelContainer>("%MainDetailsPanel");
        _mainDetails = GetNode<RichTextLabel>("%MainDetails");
        _detailsDrawer = GetNode<PanelContainer>("%DetailsDrawer");
        _drawerDetails = GetNode<RichTextLabel>("%DrawerDetails");
        _alignmentFilters = GetNode<HBoxContainer>("%AlignmentFilters");

        _categoryButtons["sects"] = GetNode<Button>("%SectsButton");
        _categoryButtons["gongfa"] = GetNode<Button>("%GongfaButton");
        _categoryButtons["crafts"] = GetNode<Button>("%CraftsButton");
        _categoryButtons["items"] = GetNode<Button>("%ItemsButton");

        _alignmentButtons["all"] = GetNode<Button>("%AllAlignButton");
        _alignmentButtons["正派"] = GetNode<Button>("%GoodAlignButton");
        _alignmentButtons["中立"] = GetNode<Button>("%NeutralAlignButton");
        _alignmentButtons["邪派"] = GetNode<Button>("%EvilAlignButton");
    }

    private void LoadData()
    {
        JsonObject sectRoot = LoadRoot("res://Data/sects.json");
        _sects = GetArray(sectRoot, "entries");

        JsonObject gongfaRoot = LoadRoot("res://Data/gongfa.json");
        _gongfaSects = GetArray(gongfaRoot, "sects");
        _gongfaTypes = GetArray(gongfaRoot, "types");
        _gongfa = GetArray(gongfaRoot, "entries");
        JsonObject wikiRoot = LoadRoot("res://Data/wiki/shaolin-gongfa-parameters.json");
        foreach (JsonObject entry in GetArray(wikiRoot, "entries").OfType<JsonObject>())
        {
            if (int.TryParse(Get(entry, "wikiId"), out int wikiId)) _gongfaWiki[wikiId] = entry;
        }

        JsonObject craftRoot = LoadRoot("res://Data/crafts.json");
        _craftTypes = GetArray(craftRoot, "types");
        _craftBooks = GetArray(craftRoot, "books");

        JsonObject itemRoot = LoadRoot("res://Data/items.json");
        _itemCategories = GetArray(itemRoot, "categories");
        _items = GetArray(itemRoot, "entries");
    }

    private void ConnectSignals()
    {
        foreach ((string key, Button button) in _categoryButtons)
        {
            string capturedKey = key;
            button.Pressed += () => SetCategory(capturedKey);
        }

        foreach ((string key, Button button) in _alignmentButtons)
        {
            string capturedKey = key;
            button.Pressed += () => SetAlignment(capturedKey);
        }

        _primaryList.ItemSelected += SelectPrimaryEntry;
        _searchBox.TextChanged += _ => RefreshCurrentContent();
        GetNode<Button>("%CloseDetailsButton").Pressed += () => _detailsDrawer.Visible = false;
        GetNode<Button>("%BackButton").Pressed += ReturnToOrigin;
    }

    private void SetCategory(string category)
    {
        _category = category;
        _alignment = "all";
        _secondaryFilter = "全部";
        _selectedPrimaryId = string.Empty;
        _detailsDrawer.Visible = false;
        _searchBox.Text = string.Empty;

        foreach ((string key, Button button) in _categoryButtons)
        {
            button.Disabled = key == category;
        }

        foreach ((string key, Button button) in _alignmentButtons)
        {
            button.Disabled = key == "all";
        }

        ConfigureCategoryLayout();
        PopulatePrimaryList();
    }

    private void ConfigureCategoryLayout()
    {
        bool isSectPage = _category == "sects";
        _alignmentFilters.Visible = isSectPage;
        _secondaryFilterScroll.Visible = !isSectPage;
        _mainDetailsPanel.Visible = isSectPage;
        _cardScroll.Visible = !isSectPage;

        switch (_category)
        {
            case "sects":
                _pageTitle.Text = "门 派 图 鉴";
                _pageSubtitle.Text = "十五大门派 · 阵营、传承与本门武学特性";
                _leftTitle.Text = "阵营与门派";
                _searchBox.PlaceholderText = "搜索门派、所在地或五行……";
                SetBackdrop("res://Assets/Legacy/characters/backgrounds/select_bg.png/背景图.png");
                break;
            case "gongfa":
                _pageTitle.Text = "功 法 图 鉴";
                _pageSubtitle.Text = "依门派与功法类型查阅天下武学";
                _leftTitle.Text = "门派传承";
                _searchBox.PlaceholderText = "搜索功法名称、效果或品级……";
                SetBackdrop("res://Assets/Legacy/taiwu/InternalStrength1.png");
                break;
            case "crafts":
                _pageTitle.Text = "技 艺 图 鉴";
                _pageSubtitle.Text = "十六类技艺 · 九品至一品典籍";
                _leftTitle.Text = "技艺门类";
                _searchBox.PlaceholderText = "搜索典籍名称或品级……";
                SetBackdrop("res://Assets/Legacy/taiwu/crafts/yuelv.webp");
                break;
            case "items":
                _pageTitle.Text = "物 品 图 鉴";
                _pageSubtitle.Text = "兵刃、护具与江湖宝物";
                _leftTitle.Text = "物品大类";
                _searchBox.PlaceholderText = "搜索物品名称、材质或描述……";
                SetBackdrop("res://Assets/Legacy/taiwu/InternalStrength.jpg");
                break;
        }
    }

    private void SetAlignment(string alignment)
    {
        _alignment = alignment;
        _selectedPrimaryId = string.Empty;
        foreach ((string key, Button button) in _alignmentButtons)
        {
            button.Disabled = key == alignment;
        }

        PopulatePrimaryList();
    }

    private void UpdateAlignmentLabels()
    {
        _alignmentButtons["all"].Text = $"全部 {_sects.Count}";
        foreach (string alignment in new[] { "正派", "中立", "邪派" })
        {
            int count = _sects.OfType<JsonObject>().Count(sect => Get(sect, "alignment") == alignment);
            _alignmentButtons[alignment].Text = $"{alignment} {count}";
        }
    }

    private void PopulatePrimaryList()
    {
        _primaryList.Clear();
        _primaryEntries.Clear();

        switch (_category)
        {
            case "sects":
                PopulateSectEntries();
                break;
            case "gongfa":
                PopulateGongfaSectEntries();
                break;
            case "crafts":
                PopulateCraftEntries();
                break;
            case "items":
                PopulateItemCategoryEntries();
                break;
        }

        if (_primaryEntries.Count == 0)
        {
            _mainDetails.Text = EmptyMessage("没有找到符合条件的门派记录");
            return;
        }

        int selectedIndex = FindPrimaryIndex(_selectedPrimaryId);
        if (selectedIndex < 0)
        {
            selectedIndex = 0;
        }

        _primaryList.Select(selectedIndex);
        SelectPrimaryEntry(selectedIndex);
    }

    private void PopulateSectEntries()
    {
        string query = _searchBox.Text.Trim();
        IEnumerable<JsonObject> entries = _sects.OfType<JsonObject>();
        if (_alignment != "all")
        {
            entries = entries.Where(sect => Get(sect, "alignment") == _alignment);
        }

        if (!string.IsNullOrEmpty(query))
        {
            entries = entries.Where(sect =>
                $"{Get(sect, "name")} {Get(sect, "location")} {Get(sect, "element")} {Get(sect, "stance")}".Contains(
                    query, StringComparison.CurrentCultureIgnoreCase));
        }

        foreach (JsonObject sect in entries)
        {
            _primaryEntries.Add(sect);
            string id = Get(sect, "id");
            int gongfaCount = _gongfa.OfType<JsonObject>().Count(gongfa => Get(gongfa, "sectId") == id);
            _primaryList.AddItem($"{Get(sect, "name")}　{Get(sect, "alignment")} · {Get(sect, "element")}　{gongfaCount}门");
        }
    }

    private void PopulateGongfaSectEntries()
    {
        foreach (JsonObject sect in _gongfaSects.OfType<JsonObject>())
        {
            _primaryEntries.Add(sect);
            string id = Get(sect, "id");
            int count = _gongfa.OfType<JsonObject>().Count(gongfa => Get(gongfa, "sectId") == id);
            _primaryList.AddItem($"{Get(sect, "name")}　{count}门 · {Get(sect, "element")}");
        }
    }

    private void PopulateCraftEntries()
    {
        foreach (JsonObject craft in _craftTypes.OfType<JsonObject>())
        {
            _primaryEntries.Add(craft);
            int count = BooksForCraft(Get(craft, "name")).Count;
            Texture2D? icon = LoadTexture($"res://Assets/Legacy/taiwu/crafts/{Get(craft, "id")}.webp");
            _primaryList.AddItem($"{Get(craft, "name")}　{count}本典籍", icon);
        }
    }

    private void PopulateItemCategoryEntries()
    {
        JsonObject all = new() { ["id"] = "all", ["name"] = "全部物品" };
        _primaryEntries.Add(all);
        _primaryList.AddItem($"全部物品　{_items.Count}件");
        foreach (JsonObject category in _itemCategories.OfType<JsonObject>())
        {
            _primaryEntries.Add(category);
            string id = Get(category, "id");
            int count = _items.OfType<JsonObject>().Count(item => Get(item, "category") == id);
            _primaryList.AddItem($"{Get(category, "name")}　{count}件");
        }
    }

    private void SelectPrimaryEntry(long index)
    {
        if (index < 0 || index >= _primaryEntries.Count)
        {
            return;
        }

        JsonObject entry = _primaryEntries[(int)index];
        _selectedPrimaryId = Get(entry, "id", Get(entry, "name"));
        _secondaryFilter = "全部";
        _detailsDrawer.Visible = false;

        if (_category == "sects")
        {
            _mainDetails.Text = FormatSect(entry);
            _mainDetails.ScrollToLine(0);
            _resultSummary.Text = $"{Get(entry, "name")} · {Get(entry, "alignment")} · {Get(entry, "element")}";
            return;
        }

        if (_category == "crafts")
        {
            SetBackdrop($"res://Assets/Legacy/taiwu/crafts/{Get(entry, "id")}.webp");
        }

        RebuildSecondaryFilters();
        RefreshCards();
    }

    private void RebuildSecondaryFilters()
    {
        ClearChildren(_secondaryFilters);

        switch (_category)
        {
            case "gongfa":
            {
                List<JsonObject> sectGongfa = GongfaForSelectedSect();
                AddSecondaryButton("全部", sectGongfa.Count);
                foreach (JsonNode? typeNode in _gongfaTypes)
                {
                    string type = typeNode?.ToString() ?? string.Empty;
                    int count = sectGongfa.Count(gongfa => Get(gongfa, "type") == type);
                    if (count > 0)
                    {
                        AddSecondaryButton(type, count);
                    }
                }

                break;
            }
            case "crafts":
            {
                string craftName = SelectedPrimaryName();
                List<JsonObject> books = BooksForCraft(craftName);
                foreach (string grade in CraftGrades)
                {
                    int count = grade == "全部" ? books.Count : books.Count(book => Get(book, "grade") == grade);
                    if (count > 0)
                    {
                        AddSecondaryButton(grade, count);
                    }
                }

                break;
            }
            case "items":
            {
                List<JsonObject> items = ItemsForSelectedCategory();
                AddSecondaryButton("全部", items.Count);
                foreach (string grade in CraftGrades.Skip(1))
                {
                    int count = items.Count(item => ToGrade(Get(item, "grade")) == grade);
                    if (count > 0)
                    {
                        AddSecondaryButton(grade, count);
                    }
                }

                break;
            }
        }
    }

    private void AddSecondaryButton(string value, int count)
    {
        Button button = CreateFilterButton($"{value}  {count}", value == _secondaryFilter);
        button.Pressed += () =>
        {
            _secondaryFilter = value;
            RebuildSecondaryFilters();
            RefreshCards();
        };
        _secondaryFilters.AddChild(button);
    }

    private void RefreshCurrentContent()
    {
        if (_category == "sects")
        {
            PopulatePrimaryList();
        }
        else
        {
            RefreshCards();
        }
    }

    private void RefreshCards()
    {
        ClearChildren(_cardGrid);
        _detailsDrawer.Visible = false;

        List<JsonObject> entries = GetFilteredCardEntries();
        int renderedCount = Math.Min(entries.Count, MaxRenderedCards);
        for (int index = 0; index < renderedCount; index++)
        {
            JsonObject capturedEntry = entries[index];
            Button card = CreateEntryCard(capturedEntry);
            card.Pressed += () => OpenDetails(capturedEntry);
            _cardGrid.AddChild(card);
        }

        string scope = SelectedPrimaryName();
        string filter = _secondaryFilter == "全部" ? "全部类别" : _secondaryFilter;
        _resultSummary.Text = entries.Count > MaxRenderedCards
            ? $"{scope} · {filter} · 共 {entries.Count} 条，当前展示前 {MaxRenderedCards} 条（可继续搜索）"
            : $"{scope} · {filter} · {entries.Count} 条";
        _cardScroll.ScrollVertical = 0;

        if (entries.Count == 0)
        {
            Label empty = new()
            {
                Text = "没有找到相符的江湖记录",
                HorizontalAlignment = HorizontalAlignment.Center,
                CustomMinimumSize = new Vector2(700, 120),
            };
            empty.AddThemeColorOverride("font_color", new Color(0.62f, 0.61f, 0.56f));
            empty.AddThemeFontSizeOverride("font_size", 18);
            _cardGrid.AddChild(empty);
        }
    }

    private List<JsonObject> GetFilteredCardEntries()
    {
        IEnumerable<JsonObject> source = _category switch
        {
            "gongfa" => GongfaForSelectedSect(),
            "crafts" => BooksForCraft(SelectedPrimaryName()),
            "items" => ItemsForSelectedCategory(),
            _ => Enumerable.Empty<JsonObject>(),
        };

        if (_secondaryFilter != "全部")
        {
            source = _category switch
            {
                "gongfa" => source.Where(entry => Get(entry, "type") == _secondaryFilter),
                "crafts" => source.Where(entry => Get(entry, "grade") == _secondaryFilter),
                "items" => source.Where(entry => ToGrade(Get(entry, "grade")) == _secondaryFilter),
                _ => source,
            };
        }

        string query = _searchBox.Text.Trim();
        if (!string.IsNullOrEmpty(query))
        {
            source = source.Where(entry => SearchText(entry).Contains(
                query, StringComparison.CurrentCultureIgnoreCase));
        }

        return source.OrderBy(entry => GradeRank(Get(entry, "grade")))
            .ThenBy(entry => Get(entry, "name"))
            .ToList();
    }

    private Button CreateEntryCard(JsonObject entry)
    {
        string grade = _category == "items" ? ToGrade(Get(entry, "grade")) : Get(entry, "grade");
        string subtitle = _category switch
        {
            "gongfa" => $"{grade} · {Get(entry, "type")}",
            "crafts" => $"{grade}　购 {Get(entry, "buyPrice")} · 售 {Get(entry, "sellPrice")}",
            "items" => $"{grade} · {Get(entry, "subCategory")}",
            _ => grade,
        };

        Button card = new()
        {
            Text = $"{Get(entry, "name")}\n{subtitle}",
            CustomMinimumSize = new Vector2(198, _category == "crafts" ? 116 : 94),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Alignment = HorizontalAlignment.Left,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseDefaultCursorShape = CursorShape.PointingHand,
            TooltipText = "点击查看完整资料",
        };

        Color gradeColor = GradeColor(grade);
        card.AddThemeFontSizeOverride("font_size", 16);
        card.AddThemeColorOverride("font_color", new Color(0.92f, 0.9f, 0.84f));
        card.AddThemeColorOverride("font_hover_color", Colors.White);
        card.AddThemeStyleboxOverride("normal", MakeCardStyle(gradeColor, false));
        card.AddThemeStyleboxOverride("hover", MakeCardStyle(gradeColor, true));
        card.AddThemeStyleboxOverride("pressed", MakeCardStyle(gradeColor, true));
        card.AddThemeStyleboxOverride("focus", MakeCardStyle(gradeColor, true));
        return card;
    }

    private Button CreateFilterButton(string text, bool active)
    {
        Button button = new()
        {
            Text = text,
            Disabled = active,
            CustomMinimumSize = new Vector2(106, 42),
            MouseDefaultCursorShape = CursorShape.PointingHand,
        };
        button.AddThemeFontSizeOverride("font_size", 15);
        button.AddThemeColorOverride("font_color", new Color(0.73f, 0.72f, 0.68f));
        button.AddThemeColorOverride("font_disabled_color", new Color(0.98f, 0.82f, 0.47f));
        button.AddThemeStyleboxOverride("normal", MakeFilterStyle(false));
        button.AddThemeStyleboxOverride("hover", MakeFilterStyle(true));
        button.AddThemeStyleboxOverride("disabled", MakeFilterStyle(true));
        return button;
    }

    private static StyleBoxFlat MakeCardStyle(Color accent, bool hover)
    {
        Color border = accent;
        border.A = hover ? 0.95f : 0.56f;
        return new StyleBoxFlat
        {
            BgColor = hover ? new Color(0.1f, 0.095f, 0.085f, 0.98f) : new Color(0.026f, 0.029f, 0.03f, 0.93f),
            BorderColor = border,
            BorderWidthLeft = hover ? 4 : 3,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 8,
            CornerRadiusTopRight = 8,
            CornerRadiusBottomLeft = 8,
            CornerRadiusBottomRight = 8,
            ContentMarginLeft = 15,
            ContentMarginRight = 10,
            ContentMarginTop = 12,
            ContentMarginBottom = 12,
        };
    }

    private static StyleBoxFlat MakeFilterStyle(bool active)
    {
        return new StyleBoxFlat
        {
            BgColor = active ? new Color(0.24f, 0.18f, 0.09f, 0.95f) : new Color(0.06f, 0.065f, 0.07f, 0.92f),
            BorderColor = active ? new Color(0.86f, 0.68f, 0.34f, 0.9f) : new Color(0.3f, 0.3f, 0.29f, 0.8f),
            BorderWidthLeft = 1,
            BorderWidthTop = 1,
            BorderWidthRight = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            ContentMarginLeft = 12,
            ContentMarginRight = 12,
        };
    }

    private void OpenDetails(JsonObject entry)
    {
        _drawerDetails.Text = _category switch
        {
            "gongfa" => FormatGongfa(entry),
            "crafts" => FormatCraftBook(entry),
            "items" => FormatItem(entry),
            _ => string.Empty,
        };
        _drawerDetails.ScrollToLine(0);
        _detailsDrawer.Visible = true;
    }

    private string FormatSect(JsonObject entry)
    {
        string sectId = Get(entry, "id");
        List<JsonObject> sectGongfa = _gongfa.OfType<JsonObject>()
            .Where(gongfa => Get(gongfa, "sectId") == sectId)
            .ToList();
        StringBuilder text = Header(Get(entry, "name"),
            $"{Get(entry, "alignment")} · {Get(entry, "location")} · {Get(entry, "stance")} · 五行 {Get(entry, "element")}");
        text.AppendLine(Escape(Get(entry, "story")));
        text.AppendLine();
        text.AppendLine(Section("门派概况"));
        text.AppendLine(Pair("敌对门派", Get(entry, "enemy")));
        text.AppendLine(Pair("恩义行为", $"{Get(entry, "favorAction")}（{Get(entry, "favorCost")}）"));
        text.AppendLine(Pair("恩义效果", Get(entry, "favorEffect")));
        text.AppendLine(Pair("周天运转", Get(entry, "zhouTian")));
        text.AppendLine(Pair("擅长技艺", Get(entry, "craftsText")));
        text.AppendLine(Pair("传授几率", Get(entry, "teachChance")));
        text.AppendLine();
        text.AppendLine(Section("门派六维"));
        text.AppendLine(FormatObject(entry["stats"] as JsonObject));
        text.AppendLine();
        text.AppendLine(Section("门派功法特性"));
        text.AppendLine(Pair("武学专长", FormatObjectPlain(entry["martialArts"] as JsonObject, true)));
        text.AppendLine(Pair("功法总数", $"{sectGongfa.Count} 门"));
        string typeSummary = string.Join("　", sectGongfa
            .GroupBy(gongfa => Get(gongfa, "type"))
            .OrderByDescending(group => group.Count())
            .Select(group => $"{group.Key} {group.Count()}"));
        text.AppendLine(Pair("功法构成", typeSummary));
        text.AppendLine();
        text.AppendLine(Section("高阶代表功法"));
        foreach (JsonObject gongfa in sectGongfa.OrderBy(item => GradeRank(Get(item, "grade"))).Take(8))
        {
            string effect = Get(gongfa, "normalEffect", "暂无效果说明");
            if (effect.Length > 72)
            {
                effect = effect[..72] + "……";
            }

            text.AppendLine($"[color={GradeHex(Get(gongfa, "grade"))}]◆ {Escape(Get(gongfa, "name"))} · {Escape(Get(gongfa, "grade"))} {Escape(Get(gongfa, "type"))}[/color]");
            text.AppendLine($"　[color=#a9a79f]{Escape(effect)}[/color]");
        }

        text.AppendLine();
        text.AppendLine(Section("门派技艺特长"));
        text.Append(FormatObject(entry["crafts"] as JsonObject, true));
        return text.ToString();
    }

    private string FormatGongfa(JsonObject entry)
    {
        StringBuilder text = Header(Get(entry, "name"),
            $"{Get(entry, "grade")} {Get(entry, "type")} · {Get(entry, "sectName")} · {Get(entry, "element")}");
        if (entry["slots"] is JsonArray slots)
        {
            text.AppendLine(Pair("功法栏位", string.Join(" · ", slots.Select(value => value?.ToString() ?? string.Empty))));
        }

        text.AppendLine(Pair("占格", Get(entry, "gridSize")));
        AppendOptional(text, entry, "castTime", "施展时间");
        AppendOptional(text, entry, "stanceCost", "架势消耗");
        AppendOptional(text, entry, "qiCost", "提气消耗");
        AppendOptional(text, entry, "shixu", "施展次序");
        text.AppendLine();
        text.AppendLine(Section("发挥需求"));
        text.AppendLine(FormatObject(entry["requirements"] as JsonObject));
        AppendWikiParameters(text, entry);
        AppendOptionalSection(text, entry, "specialEffect", "特殊效果");
        text.AppendLine();
        text.AppendLine(Section("正练效果"));
        text.AppendLine(Escape(Get(entry, "normalEffect", "暂无记录")));
        text.AppendLine();
        text.AppendLine(Section("逆练效果"));
        text.Append(Escape(Get(entry, "reverseEffect", "暂无记录")));
        return text.ToString();
    }

    private void AppendWikiParameters(StringBuilder text, JsonObject entry)
    {
        if (!int.TryParse(Get(entry, "wikiId"), out int wikiId) || !_gongfaWiki.TryGetValue(wikiId, out JsonObject? wiki)) return;
        text.AppendLine();
        text.AppendLine(Section("灰机 Wiki 校准参数"));
        text.AppendLine(Pair("校准状态", Get(wiki, "wikiVerified") == "true" ? $"已校准 · {Get(wiki, "wikiVerifiedAt")}" : "待补充校准"));
        AppendOptional(text, wiki, "training", "修炼路径");
        AppendOptional(text, wiki, "goneMad", "走火入魔");

        if (wiki["wikiParameters"] is JsonObject sections)
        {
            foreach ((string heading, JsonNode? values) in sections)
            {
                text.AppendLine($"[color=#84b9aa]{Escape(heading)}[/color]");
                if (values is JsonArray items)
                {
                    foreach (JsonNode? item in items) text.AppendLine($"　· {Escape(item?.ToString() ?? string.Empty)}");
                }
            }
        }

        if (wiki["rawParameters"] is JsonObject raw)
        {
            text.AppendLine("[color=#84b9aa]原始配置字段[/color]");
            foreach ((string key, JsonNode? value) in raw)
            {
                text.AppendLine($"　{Pair(RawParameterLabel(key), value?.ToString() ?? string.Empty)}");
            }
        }

        string sourceUrl = Get(wiki, "sourceUrl");
        if (!string.IsNullOrWhiteSpace(sourceUrl)) text.AppendLine($"[url={sourceUrl}]打开灰机 Wiki 功法原页[/url]");
    }

    private static string RawParameterLabel(string key) => key switch
    {
        "Grade" => "原始品级", "GridCost" => "占格", "BookId" => "秘籍编号",
        "CanObtainByAdventure" => "可由奇遇获得", "IsNonPublic" => "不传之秘", "OrderIdInSect" => "门派排序",
        "DirectEffectID" => "正练效果编号", "ReverseEffectID" => "逆练效果编号", "PracticeType" => "修炼类型",
        "SkillBreakPlateId" => "突破盘编号", "BreakStart" => "修炼起点", "BreakEnd" => "修炼终点",
        "GoneMadInnerInjury" => "走火入魔为内伤", "GoneMadInjuredPart" => "走火受伤部位", "GoneMadInjuryValue" => "走火伤势",
        "GoneMadQiDisorder" => "内息紊乱", "TotalObtainableNeili" => "内力累计上限", "ObtainedNeiliPerLoop" => "每周天内力",
        "PrepareTotalProgress" => "施展进度", "MobilityCost" => "移动力消耗", "BreathStanceTotalCost" => "提气架势总消耗",
        "BaseInnerRatio" => "基础内伤比例", "InnerRatioChangeRange" => "内外功比例调整", "Penetrate" => "破体破气",
        "DistanceAdditionWhenCast" => "攻击距离", "TotalHit" => "总命中", "PerHitDamageRateDistribution" => "每段伤害分布",
        _ => key,
    };

    private static string FormatCraftBook(JsonObject entry)
    {
        StringBuilder text = Header(Get(entry, "name"), $"{Get(entry, "grade")} · {Get(entry, "craft")}典籍");
        text.AppendLine("习得对应技艺知识，可用于事件判定、人物交往与生产活动。");
        text.AppendLine();
        text.AppendLine(Section("交易参考"));
        text.AppendLine(Pair("购入", Get(entry, "buyPrice")));
        text.Append(Pair("售出", Get(entry, "sellPrice")));
        return text.ToString();
    }

    private static string FormatItem(JsonObject entry)
    {
        string grade = ToGrade(Get(entry, "grade"));
        StringBuilder text = Header(Get(entry, "name"), $"{grade} · {Get(entry, "subCategory")} · {Get(entry, "materialType", "江湖物品")}");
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

    private List<JsonObject> GongfaForSelectedSect()
    {
        return _gongfa.OfType<JsonObject>()
            .Where(gongfa => Get(gongfa, "sectId") == _selectedPrimaryId)
            .ToList();
    }

    private List<JsonObject> BooksForCraft(string craftName)
    {
        return _craftBooks.OfType<JsonObject>()
            .Where(book => Get(book, "craft") == craftName)
            .ToList();
    }

    private List<JsonObject> ItemsForSelectedCategory()
    {
        return _items.OfType<JsonObject>()
            .Where(item => _selectedPrimaryId == "all" || Get(item, "category") == _selectedPrimaryId)
            .ToList();
    }

    private string SelectedPrimaryName()
    {
        JsonObject? selected = _primaryEntries.FirstOrDefault(entry =>
            Get(entry, "id", Get(entry, "name")) == _selectedPrimaryId);
        return selected is null ? string.Empty : Get(selected, "name");
    }

    private int FindPrimaryIndex(string id)
    {
        for (int index = 0; index < _primaryEntries.Count; index++)
        {
            JsonObject entry = _primaryEntries[index];
            if (Get(entry, "id", Get(entry, "name")) == id)
            {
                return index;
            }
        }

        return -1;
    }

    private static string SearchText(JsonObject entry)
    {
        return string.Join(' ', entry.Select(pair => pair.Value?.ToJsonString() ?? string.Empty));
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

    private static JsonArray GetArray(JsonObject root, string property)
    {
        return root[property]?.AsArray() ?? new JsonArray();
    }

    private void SetBackdrop(string path)
    {
        Texture2D? texture = LoadTexture(path);
        if (texture is not null)
        {
            _backdrop.Texture = texture;
        }
    }

    private static Texture2D? LoadTexture(string path)
    {
        return ResourceLoader.Exists(path) ? ResourceLoader.Load<Texture2D>(path) : null;
    }

    private static void ClearChildren(Node parent)
    {
        foreach (Node child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    private static Color GradeColor(string grade) => Color.FromHtml(GradeHex(grade));

    private static string GradeHex(string grade)
    {
        return grade switch
        {
            "一品" or "1" => "#ff4b4b",
            "二品" or "2" => "#ff8a35",
            "三品" or "3" => "#ffd21f",
            "四品" or "4" => "#b96cff",
            "五品" or "5" => "#2fd6ee",
            "六品" or "6" => "#4f92ff",
            "七品" or "7" => "#37d47a",
            "八品" or "8" => "#a8b4c8",
            _ => "#a8a8b4",
        };
    }

    private static int GradeRank(string grade)
    {
        return grade switch
        {
            "一品" or "1" => 1,
            "二品" or "2" => 2,
            "三品" or "3" => 3,
            "四品" or "4" => 4,
            "五品" or "5" => 5,
            "六品" or "6" => 6,
            "七品" or "7" => 7,
            "八品" or "8" => 8,
            "九品" or "9" => 9,
            _ => 99,
        };
    }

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
            _ => rawGrade,
        };
    }

    private static StringBuilder Header(string title, string subtitle)
    {
        StringBuilder text = new();
        text.AppendLine($"[font_size=34][color=#ecd79d]{Escape(title)}[/color][/font_size]");
        text.AppendLine($"[color=#aab5ad]{Escape(subtitle)}[/color]");
        text.AppendLine("[color=#786b50]━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━[/color]");
        text.AppendLine();
        return text;
    }

    private static string Section(string title) => $"[font_size=20][color=#d9b866]{Escape(title)}[/color][/font_size]";

    private static string Pair(string label, string value) => $"[color=#a9a18f]{Escape(label)}[/color]　{Escape(value)}";

    private static string EmptyMessage(string value) => $"[center][color=#aaa398]{Escape(value)}[/color][/center]";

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

            parts.Add($"[color=#aaa398]{Escape(key)}[/color] [color={GradeLetterHex(value)}]{Escape(value)}[/color]");
        }

        return parts.Count == 0 ? "暂无记录" : string.Join("　　", parts);
    }

    private static string FormatObjectPlain(JsonObject? values, bool skipEmpty)
    {
        if (values is null)
        {
            return "暂无记录";
        }

        return string.Join("　", values
            .Where(pair => !skipEmpty || (pair.Value?.ToString() ?? "-") != "-")
            .Select(pair => $"{pair.Key} {pair.Value}"));
    }

    private static string GradeLetterHex(string grade)
    {
        return grade switch
        {
            "A" => "#f6c84c",
            "B" => "#a4dc54",
            "C" => "#66a7ff",
            "D" => "#a9a9b1",
            _ => "#66666f",
        };
    }

    private static void AppendOptional(StringBuilder text, JsonObject entry, string key, string label)
    {
        string value = Get(entry, key);
        if (!string.IsNullOrWhiteSpace(value))
        {
            text.AppendLine(Pair(label, value));
        }
    }

    private static void AppendOptionalSection(StringBuilder text, JsonObject entry, string key, string label)
    {
        string value = Get(entry, key);
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        text.AppendLine();
        text.AppendLine(Section(label));
        text.AppendLine(Escape(value));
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
        text.AppendLine(string.Join("　　", values.OfType<JsonObject>()
            .Select(value => $"{Escape(Get(value, "type"))} {Escape(Get(value, "value"))}")));
    }

    private static string Get(JsonObject entry, string key, string fallback = "")
    {
        string? value = entry[key]?.ToString();
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static string Escape(string value) => value.Replace("[", "［").Replace("]", "］");

    private void ReturnToOrigin()
    {
        GetTree().ChangeSceneToFile(RunState.CodexReturnScene);
    }
}
