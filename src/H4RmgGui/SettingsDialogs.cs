using System.Text.Json;
using H4Rmg.Engine;

namespace H4RmgGui;

public sealed class FineTuningState
{
    public bool HasUnderground { get; set; } = true;
    public UndergroundStyle UndergroundStyle { get; set; } = UndergroundStyle.BranchingLabyrinth;
    public bool EnablePortals { get; set; } = true;
    public bool RandomizeBiomesAndLayout { get; set; } = true;
    public bool BiomeMatchedTowns { get; set; } = false;
    public bool AntiStealGuards { get; set; } = false;
    public bool WanderingArmies { get; set; } = false;
    public bool PirateShips { get; set; } = true;
    public bool ExperimentalSchoolSkills { get; set; } = false;
    public bool EnableBossHeroes { get; set; } = true;

    // Guaranteed Starter Objects per Player
    public bool StarterWoodAndOre { get; set; } = true;
    public bool StarterGoldMine { get; set; } = true;
    public bool StarterRareMines { get; set; } = true;
    public bool StarterDwellings { get; set; } = true;
    public bool StarterShrines { get; set; } = true;
    public bool StarterLearningStone { get; set; } = true;
    public bool StarterStables { get; set; } = true;
    public bool StarterWindmill { get; set; } = true;
    public bool StarterBlacksmithOrMarket { get; set; } = false;
    public bool StarterSkillSchool { get; set; } = true;
    public bool StarterArtifact { get; set; } = true;

    public int TreasurePercent { get; set; } = 100;
    public int ArtifactPercent { get; set; } = 100;
    public int GuardPercent { get; set; } = 100;
    public int ForestPercent { get; set; } = 100;
    public int MountainPercent { get; set; } = 100;
    public int DecorPercent { get; set; } = 100;
    public int MicroBiomeCount { get; set; } = 14;
    public int NeutralTownsOverride { get; set; } = -1; // -1 = template default, 0..16 = exact count

    // Optional separate fine-tuning sliders for the Underground layer (Z=1)
    public bool SeparateUndergroundSliders { get; set; } = false;
    public int UgTreasurePercent { get; set; } = 130;
    public int UgArtifactPercent { get; set; } = 130;
    public int UgGuardPercent { get; set; } = 100;
    public int UgDecorPercent { get; set; } = 100;

    public UndergroundTuningOptions ToUndergroundTuning() => new(
        UseSeparateSliders: SeparateUndergroundSliders,
        TreasureMultiplier: UgTreasurePercent / 100.0,
        ArtifactMultiplier: UgArtifactPercent / 100.0,
        GuardMultiplier: UgGuardPercent / 100.0,
        DecorDensity: UgDecorPercent / 100.0
    );

    public StarterGuarantees ToStarterGuarantees() => new(
        WoodAndOreMines: StarterWoodAndOre,
        GoldMine: StarterGoldMine,
        RareMines: StarterRareMines,
        StarterDwellings: StarterDwellings,
        StarterShrines: StarterShrines,
        LearningStone: StarterLearningStone,
        Stables: StarterStables,
        Windmill: StarterWindmill,
        BlacksmithOrMarket: StarterBlacksmithOrMarket,
        SkillSchool: StarterSkillSchool,
        StarterArtifact: StarterArtifact
    );
}

/// <summary>
/// Persists user preferences (Language, Game Profile, Data/Maps folders per profile,
/// Fine Tuning, Starter Guarantees, Balance, Scripts, and Catalog filters)
/// to templates/rmg_preferences.json so every next launch keeps the user's exact setup!
/// </summary>
public sealed class RmgUserPreferences
{
    public int Language { get; set; } = 1;     // 0 = Russian, 1 = English
    public int GameProfile { get; set; } = 0;  // 0 = Equilibris 3.51, 1 = HoMM 4 Complete
    public string? EquiDataDir { get; set; }
    public string? EquiOutDir { get; set; }
    public string? CompDataDir { get; set; }
    public string? CompOutDir { get; set; }

    public bool HasUnderground { get; set; } = true;
    public int UndergroundStyle { get; set; } = 0;
    public bool SeparateUndergroundSliders { get; set; } = false;
    public int UgTreasurePercent { get; set; } = 130;
    public int UgArtifactPercent { get; set; } = 130;
    public int UgGuardPercent { get; set; } = 100;
    public int UgDecorPercent { get; set; } = 100;
    public bool EnablePortals { get; set; } = true;
    public bool RandomizeBiomesAndLayout { get; set; } = true;
    public bool BiomeMatchedTowns { get; set; } = false;
    public bool AntiStealGuards { get; set; } = false;
    public bool WanderingArmies { get; set; } = false;
    public bool PirateShips { get; set; } = true;
    public bool ExperimentalSchoolSkills { get; set; } = false;
    public bool EnableBossHeroes { get; set; } = true;
    public int NeutralTownsOverride { get; set; } = -1;

    public bool StarterWoodAndOre { get; set; } = true;
    public bool StarterGoldMine { get; set; } = true;
    public bool StarterRareMines { get; set; } = true;
    public bool StarterDwellings { get; set; } = true;
    public bool StarterShrines { get; set; } = true;
    public bool StarterLearningStone { get; set; } = true;
    public bool StarterStables { get; set; } = true;
    public bool StarterWindmill { get; set; } = true;
    public bool StarterBlacksmithOrMarket { get; set; } = false;
    public bool StarterSkillSchool { get; set; } = true;
    public bool StarterArtifact { get; set; } = true;

    public bool EnforceBalance { get; set; } = false;
    public bool MirrorNeutralTowns { get; set; } = true;
    public bool BalanceMicroBiomes { get; set; } = true;
    public bool BalancePowerUps { get; set; } = true;
    public bool BalanceArtifactsAndResources { get; set; } = true;
    public bool BanImbaSpells { get; set; } = true;

    public bool EnableAiWeeklyResources { get; set; } = true;
    public bool EnableArtifactBuyerShop { get; set; } = true;
    public bool EnableRandomEvents { get; set; } = true;
    public bool EnableWorldWeeks { get; set; } = true;
    public int RandomEventCount { get; set; } = 3;
    public bool EvPandorasBoxes { get; set; } = true;
    public bool EvLivingDecor { get; set; } = true;
    public bool EvRoadside { get; set; } = true;
    public bool EvSeerMiniQuests { get; set; } = true;
    public bool EvCourierAndPass { get; set; } = true;
    public int VictoryMode { get; set; } = 0;

    public List<string>? EnabledBaseBiomeIds { get; set; }
    public List<string>? EnabledMicroBiomeIds { get; set; }
    public List<int>? AllowedArtifactIds { get; set; }
    public List<string>? EnabledBuildings { get; set; }

    public static string ResolveConfigPath()
    {
        string local = Path.Combine(AppContext.BaseDirectory, "templates", "rmg_preferences.json");
        if (Directory.Exists(Path.Combine(AppContext.BaseDirectory, "templates")))
            return local;
        string dev = @"d:\Downloads\h4project\templates\rmg_preferences.json";
        if (Directory.Exists(@"d:\Downloads\h4project\templates"))
            return dev;
        Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "templates"));
        return local;
    }

    public static RmgUserPreferences? LoadRaw()
    {
        try
        {
            string path = ResolveConfigPath();
            if (!File.Exists(path)) return null;
            return JsonSerializer.Deserialize<RmgUserPreferences>(File.ReadAllText(path));
        }
        catch { return null; }
    }

    public static RmgUserPreferences? LoadInto(FineTuningState ft, ref BalanceOptions bal, ScriptsState sc)
    {
        var p = LoadRaw();
        if (p == null) return null;
        try
        {
            ft.HasUnderground = p.HasUnderground;
            ft.UndergroundStyle = Enum.IsDefined(typeof(H4Rmg.Engine.UndergroundStyle), p.UndergroundStyle)
                ? (H4Rmg.Engine.UndergroundStyle)p.UndergroundStyle
                : H4Rmg.Engine.UndergroundStyle.BranchingLabyrinth;
            ft.SeparateUndergroundSliders = p.SeparateUndergroundSliders;
            ft.UgTreasurePercent = Math.Clamp(p.UgTreasurePercent, 50, 1000);
            ft.UgArtifactPercent = Math.Clamp(p.UgArtifactPercent, 0, 1000);
            ft.UgGuardPercent    = Math.Clamp(p.UgGuardPercent, 50, 500);
            ft.UgDecorPercent    = Math.Clamp(p.UgDecorPercent, 0, 500);
            ft.EnablePortals = p.EnablePortals;
            ft.RandomizeBiomesAndLayout = p.RandomizeBiomesAndLayout;
            ft.BiomeMatchedTowns = p.BiomeMatchedTowns;
            ft.AntiStealGuards = p.AntiStealGuards;
            ft.WanderingArmies = p.WanderingArmies;
            ft.PirateShips = p.PirateShips;
            ft.ExperimentalSchoolSkills = p.ExperimentalSchoolSkills;
            ft.EnableBossHeroes = p.EnableBossHeroes;
            ft.NeutralTownsOverride = Math.Clamp(p.NeutralTownsOverride, -1, 16);
            ft.StarterWoodAndOre = p.StarterWoodAndOre;
            ft.StarterGoldMine = p.StarterGoldMine;
            ft.StarterRareMines = p.StarterRareMines;
            ft.StarterDwellings = p.StarterDwellings;
            ft.StarterShrines = p.StarterShrines;
            ft.StarterLearningStone = p.StarterLearningStone;
            ft.StarterStables = p.StarterStables;
            ft.StarterWindmill = p.StarterWindmill;
            ft.StarterBlacksmithOrMarket = p.StarterBlacksmithOrMarket;
            ft.StarterSkillSchool = p.StarterSkillSchool;
            ft.StarterArtifact = p.StarterArtifact;

            bal = new BalanceOptions(p.EnforceBalance, p.MirrorNeutralTowns, p.BalanceMicroBiomes, p.BalancePowerUps, p.BalanceArtifactsAndResources, p.BanImbaSpells);
            sc.EnableAiWeeklyResources = p.EnableAiWeeklyResources;
            sc.EnableArtifactBuyerShop = p.EnableArtifactBuyerShop;
            sc.EnableRandomEvents = p.EnableRandomEvents;
            sc.EnableWorldWeeks = p.EnableWorldWeeks;
            sc.RandomEventCount = Math.Clamp(p.RandomEventCount, 0, 15);
            sc.EvPandorasBoxes = p.EvPandorasBoxes;
            sc.EvLivingDecor = p.EvLivingDecor;
            sc.EvRoadside = p.EvRoadside;
            sc.EvSeerMiniQuests = p.EvSeerMiniQuests;
            sc.EvCourierAndPass = p.EvCourierAndPass;
            sc.VictoryMode = Enum.IsDefined(typeof(DynamicVictoryMode), p.VictoryMode)
                ? (DynamicVictoryMode)p.VictoryMode
                : DynamicVictoryMode.AutoSurprise;
        }
        catch { /* ignore malformed user JSON */ }
        return p;
    }

    public static void SaveFrom(
        FineTuningState ft, BalanceOptions bal, ScriptsState sc,
        int language, int gameProfile,
        string equiDataDir, string equiOutDir, string compDataDir, string compOutDir,
        HashSet<string>? enabledBaseBiomes = null,
        HashSet<string>? enabledMicroBiomes = null,
        HashSet<int>? allowedArtifacts = null,
        HashSet<string>? enabledBuildings = null)
    {
        try
        {
            var p = new RmgUserPreferences
            {
                Language = language,
                GameProfile = gameProfile,
                EquiDataDir = equiDataDir,
                EquiOutDir = equiOutDir,
                CompDataDir = compDataDir,
                CompOutDir = compOutDir,
                HasUnderground = ft.HasUnderground,
                UndergroundStyle = (int)ft.UndergroundStyle,
                SeparateUndergroundSliders = ft.SeparateUndergroundSliders,
                UgTreasurePercent = ft.UgTreasurePercent,
                UgArtifactPercent = ft.UgArtifactPercent,
                UgGuardPercent = ft.UgGuardPercent,
                UgDecorPercent = ft.UgDecorPercent,
                EnablePortals = ft.EnablePortals,
                RandomizeBiomesAndLayout = ft.RandomizeBiomesAndLayout,
                BiomeMatchedTowns = ft.BiomeMatchedTowns,
                AntiStealGuards = ft.AntiStealGuards,
                WanderingArmies = ft.WanderingArmies,
                PirateShips = ft.PirateShips,
                ExperimentalSchoolSkills = ft.ExperimentalSchoolSkills,
                EnableBossHeroes = ft.EnableBossHeroes,
                NeutralTownsOverride = ft.NeutralTownsOverride,
                StarterWoodAndOre = ft.StarterWoodAndOre,
                StarterGoldMine = ft.StarterGoldMine,
                StarterRareMines = ft.StarterRareMines,
                StarterDwellings = ft.StarterDwellings,
                StarterShrines = ft.StarterShrines,
                StarterLearningStone = ft.StarterLearningStone,
                StarterStables = ft.StarterStables,
                StarterWindmill = ft.StarterWindmill,
                StarterBlacksmithOrMarket = ft.StarterBlacksmithOrMarket,
                StarterSkillSchool = ft.StarterSkillSchool,
                StarterArtifact = ft.StarterArtifact,
                EnforceBalance = bal.EnforceBalance,
                MirrorNeutralTowns = bal.MirrorNeutralTowns,
                BalanceMicroBiomes = bal.BalanceMicroBiomes,
                BalancePowerUps = bal.BalancePowerUps,
                BalanceArtifactsAndResources = bal.BalanceArtifactsAndResources,
                BanImbaSpells = bal.BanImbaSpells,
                EnableAiWeeklyResources = sc.EnableAiWeeklyResources,
                EnableArtifactBuyerShop = sc.EnableArtifactBuyerShop,
                EnableRandomEvents = sc.EnableRandomEvents,
                EnableWorldWeeks = sc.EnableWorldWeeks,
                RandomEventCount = sc.RandomEventCount,
                EvPandorasBoxes = sc.EvPandorasBoxes,
                EvLivingDecor = sc.EvLivingDecor,
                EvRoadside = sc.EvRoadside,
                EvSeerMiniQuests = sc.EvSeerMiniQuests,
                EvCourierAndPass = sc.EvCourierAndPass,
                VictoryMode = (int)sc.VictoryMode,
                EnabledBaseBiomeIds = enabledBaseBiomes?.ToList(),
                EnabledMicroBiomeIds = enabledMicroBiomes?.ToList(),
                AllowedArtifactIds = allowedArtifacts?.ToList(),
                EnabledBuildings = enabledBuildings?.ToList()
            };
            string path = ResolveConfigPath();
            File.WriteAllText(path, JsonSerializer.Serialize(p, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { /* ignore read-only dir */ }
    }
}

public sealed class FineTuningDialog : Form
{
    public FineTuningDialog(FineTuningState state, H4Core.Maps.H4Language lang = H4Core.Maps.H4Language.Russian)
    {
        bool en = lang == H4Core.Maps.H4Language.English;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en ? "Fine Tuning" : "Тонкая настройка генерации";
        Size = new Size(640, 680);
        MinimumSize = new Size(520, 560);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(14) };
        Controls.Add(scroll);

        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
        scroll.Controls.Add(tbl);

        int row = 0;
        void AddHeader(string title)
        {
            var l = new Label
            {
                Text = title,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(2, row == 0 ? 2 : 12, 2, 6),
                Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 200, 95)
            };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(l, 0, row);
            tbl.SetColumnSpan(l, 2);
            row++;
        }

        CheckBox AddCheck(string text, bool initial, Color color)
        {
            var cb = new CheckBox { Text = text, AutoSize = true, Checked = initial, ForeColor = color, Dock = DockStyle.Fill, Margin = new Padding(4, 3, 4, 3) };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(cb, 0, row);
            tbl.SetColumnSpan(cb, 2);
            row++;
            return cb;
        }

        TrackBar AddSlider(string label, int min, int max, int val, int tick, string suffix, Color valColor)
        {
            var lbl = new Label { Text = label, AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(4, 4, 6, 4) };
            var valLbl = new Label { Text = $"{val}{suffix}", AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, ForeColor = valColor, Margin = new Padding(6, 0, 0, 0) };
            var trk = new TrackBar { Minimum = min, Maximum = max, Value = Math.Clamp(val, min, max), TickFrequency = tick, AutoSize = true, Dock = DockStyle.Fill };
            trk.ValueChanged += (_, _) => valLbl.Text = $"{trk.Value}{suffix}";

            var wrap = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill };
            wrap.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            wrap.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            wrap.Controls.Add(trk, 0, 0);
            wrap.Controls.Add(valLbl, 1, 0);

            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(lbl, 0, row);
            tbl.Controls.Add(wrap, 1, row);
            row++;
            return trk;
        }

        // 1. PERCENTAGE SLIDERS ON TOP!
        AddHeader(en ? "Object & Landscape Density (Surface & Underground)" : "Плотность объектов и ландшафта (поверхность и подземелье)");
        var trkTreasure = AddSlider(en ? "Resources & Loot:" : "Ресурсы (общий):", 50, 1000, state.TreasurePercent, 100, "%", Color.Gold);
        var trkArtifacts = AddSlider(en ? "Artifacts:" : "Артефакты:", 0, 1000, state.ArtifactPercent, 100, "%", Color.FromArgb(220, 160, 255));
        var trkGuards = AddSlider(en ? "Guard Strength:" : "Сила охраны:", 50, 500, state.GuardPercent, 50, "%", Color.Salmon);
        var trkForests = AddSlider(en ? "Forest Density:" : "Плотность лесов:", 0, 500, state.ForestPercent, 50, "%", Color.LightGreen);
        var trkMountains = AddSlider(en ? "Mountains & Rocks:" : "Горы и скалы:", 0, 500, state.MountainPercent, 50, "%", Color.LightGray);
        var trkDecor = AddSlider(en ? "Decorations:" : "Декорации:", 0, 500, state.DecorPercent, 50, "%", Color.SkyBlue);
        var trkMicro = AddSlider(en ? "Mini-Biomes:" : "Мини-биомы:", 0, 60, state.MicroBiomeCount, 10, en ? " pcs" : " шт.", Color.FromArgb(180, 235, 255));

        // Neutral Towns override (-1 = template default, 0..16 = exact count)
        var lblNeutral = new Label { Text = en ? "Neutral Towns:" : "Нейтральные города:", AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(4, 4, 6, 4) };
        string FmtNeutral(int v) => v < 0 ? (en ? "Auto" : "Авто") : v.ToString();
        var valNeutral = new Label { Text = FmtNeutral(state.NeutralTownsOverride), AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, ForeColor = Color.FromArgb(255, 210, 120), Margin = new Padding(6, 0, 0, 0) };
        var trkNeutral = new TrackBar { Minimum = -1, Maximum = 16, Value = Math.Clamp(state.NeutralTownsOverride, -1, 16), TickFrequency = 2, AutoSize = true, Dock = DockStyle.Fill };
        trkNeutral.ValueChanged += (_, _) => valNeutral.Text = FmtNeutral(trkNeutral.Value);
        var wrapNeutral = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill };
        wrapNeutral.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        wrapNeutral.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        wrapNeutral.Controls.Add(trkNeutral, 0, 0);
        wrapNeutral.Controls.Add(valNeutral, 1, 0);
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(lblNeutral, 0, row);
        tbl.Controls.Add(wrapNeutral, 1, row);
        row++;

        // 2. WORLD & BIOME MECHANICS CHECKBOXES BELOW SLIDERS (persisted to rmg_preferences.json!)
        AddHeader(en ? "World & Biome Mechanics (saved in rmg_preferences.json)" : "Механики мира и биомов (сохраняются в rmg_preferences.json)");
        var chkUg = AddCheck(en ? "Enable Underground (Level 2 + Gates)" : "Включить подземелье (2-й уровень + входы)", state.HasUnderground, Color.FromArgb(140, 245, 165));

        var lblUgStyle = new Label { Text = en ? "Underground Style:" : "Тип подземелья:", AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(180, 235, 195), Margin = new Padding(18, 2, 6, 4) };
        var cmbUgStyle = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(44, 50, 62),
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 4)
        };
        cmbUgStyle.Items.AddRange(en
            ? new object[]
            {
                "Branching Labyrinth (winding corridors & treasure alcoves)",
                "Pocket Caves (many small caves + 45% chance of rich Mega-Dungeon!)",
                "Auto-Mix (Labyrinth / Pocket Caves / Caverns / Rift)"
            }
            : new object[]
            {
                "Ветвистый лабиринт (извилистые ходы и тупики с лутом)",
                "Куча мелких пещер (45% шанс прорыва в жирное мега-подземелье!)",
                "Авто-микс (Лабиринт / Мелкие пещеры / Гроты / Разлом)"
            });
        cmbUgStyle.SelectedIndex = Math.Clamp((int)state.UndergroundStyle, 0, cmbUgStyle.Items.Count - 1);
        cmbUgStyle.Enabled = chkUg.Checked;
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(lblUgStyle, 0, row);
        tbl.Controls.Add(cmbUgStyle, 1, row);
        row++;

        // Dedicated toggle + collapsible panel for Separate Underground Sliders!
        var chkSepUg = AddCheck(
            en ? "Separate sliders for underground (fine-tune caves independently)"
               : "Отдельные ползунки для подземелья (тонкая настройка пещер)",
            state.SeparateUndergroundSliders,
            Color.FromArgb(165, 225, 255));
        chkSepUg.Margin = new Padding(18, 2, 4, 4);

        var ugPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            BackColor = Color.FromArgb(36, 42, 54),
            Padding = new Padding(10, 6, 8, 6),
            Margin = new Padding(16, 2, 4, 8)
        };
        ugPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        ugPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

        int ugRow = 0;
        TrackBar AddUgSlider(string label, int min, int max, int val, int tick, string suffix, Color valColor)
        {
            var lbl = new Label { Text = label, AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(4, 3, 6, 3), ForeColor = Color.FromArgb(215, 226, 240) };
            var valLbl = new Label { Text = $"{val}{suffix}", AutoSize = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, ForeColor = valColor, Margin = new Padding(6, 0, 0, 0) };
            var trk = new TrackBar { Minimum = min, Maximum = max, Value = Math.Clamp(val, min, max), TickFrequency = tick, AutoSize = true, Dock = DockStyle.Fill };
            trk.ValueChanged += (_, _) => valLbl.Text = $"{trk.Value}{suffix}";

            var wrap = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill };
            wrap.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            wrap.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            wrap.Controls.Add(trk, 0, 0);
            wrap.Controls.Add(valLbl, 1, 0);

            ugPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ugPanel.Controls.Add(lbl, 0, ugRow);
            ugPanel.Controls.Add(wrap, 1, ugRow);
            ugRow++;
            return trk;
        }

        var trkUgTreasure  = AddUgSlider(en ? "Underground — Resources & Loot:" : "Подземелье — Ресурсы и лут:", 50, 1000, state.UgTreasurePercent, 100, "%", Color.Gold);
        var trkUgArtifacts = AddUgSlider(en ? "Underground — Artifacts:"        : "Подземелье — Артефакты:",     0, 1000, state.UgArtifactPercent, 100, "%", Color.FromArgb(220, 160, 255));
        var trkUgGuards    = AddUgSlider(en ? "Underground — Guard Strength:"   : "Подземелье — Сила охраны:",   50, 500,  state.UgGuardPercent,    50,  "%", Color.Salmon);
        var trkUgDecor     = AddUgSlider(en ? "Underground — Decorations:"      : "Подземелье — Декорации:",     0, 500,   state.UgDecorPercent,    50,  "%", Color.SkyBlue);

        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(ugPanel, 0, row);
        tbl.SetColumnSpan(ugPanel, 2);
        row++;

        void SyncUgControls()
        {
            bool ugOn = chkUg.Checked;
            cmbUgStyle.Enabled = ugOn;
            chkSepUg.Enabled = ugOn;
            bool showSliders = ugOn && chkSepUg.Checked;
            ugPanel.Visible = showSliders;
            ugPanel.Enabled = showSliders;
        }
        chkUg.CheckedChanged += (_, _) => SyncUgControls();
        chkSepUg.CheckedChanged += (_, _) => SyncUgControls();
        SyncUgControls();
        var chkPortals = AddCheck(en ? "Enable Portals, Teleporters & Whirlpools" : "Включить порталы, телепорты и водовороты", state.EnablePortals, Color.FromArgb(225, 232, 242));
        var chkRand = AddCheck(en ? "Full Random (30 base biomes, layout rotation & jitter)" : "Полный рандом (30 базовых биомов, поворот и смещение зон)", state.RandomizeBiomesAndLayout, Color.FromArgb(145, 215, 255));
        var chkBiomeTowns = AddCheck(en ? "Biome-Matched Towns (native terrain bonus)" : "Города по родным биомам (бонус родной земли, без штрафа)", state.BiomeMatchedTowns, Color.FromArgb(200, 235, 165));
        var chkAntiSteal = AddCheck(en ? "Anti-Steal Guards (guard stands directly on loot)" : "Режим «Антивор» (охрана прямо на клетке с лутом)", state.AntiStealGuards, Color.FromArgb(255, 200, 150));
        var chkWander = AddCheck(en ? "Wandering Neutral Armies (land & sea patrols)" : "Бродячие нейтральные армии (суша и море)", state.WanderingArmies, Color.FromArgb(255, 225, 130));
        var chkPirates = AddCheck(en ? "Pirate Ships & Sea Monsters (pirates, mermaids, sea monsters)" : "Пиратские корабли и морские твари (пираты, русалки, морские чудовища)", state.PirateShips, Color.FromArgb(135, 210, 255));
        var chkBossHeroes = AddCheck(en ? "Neutral Hero-Bosses in Treasure Vaults (carrying droppable artifacts)" : "Нейтральные герои-боссы в сокровищницах (с артефактами в трофеях)", state.EnableBossHeroes, Color.FromArgb(255, 185, 110));
        var chkExpSkills = AddCheck(en ? "Non-standard skills in academies (beta)" : "Нестандартные навыки в академиях (бета)", state.ExperimentalSchoolSkills, Color.FromArgb(220, 185, 255));

        // 3. GUARANTEED STARTER OBJECTS PER PLAYER (saved in rmg_preferences.json!)
        AddHeader(en ? "Guaranteed Starter Objects per Player" : "Обязательные стартовые объекты у каждого игрока");
        var chkStWoodOre  = AddCheck(en ? "Sawmill & Ore Pit (near starting town)" : "Лесопилка и Рудная шахта (рядом со стартом)", state.StarterWoodAndOre, Color.FromArgb(220, 235, 200));
        var chkStGold     = AddCheck(en ? "Gold Mine (guaranteed in every starting zone)" : "Золотая шахта (в каждой стартовой зоне)", state.StarterGoldMine, Color.Gold);
        var chkStRare     = AddCheck(en ? "Rare Resource Mines (Crystal / Sulfur / Mercury / Gems)" : "Шахты редких ресурсов (кристалл / сера / ртуть / самоцветы)", state.StarterRareMines, Color.FromArgb(195, 185, 255));
        var chkStDwell    = AddCheck(en ? "Starter Creature Dwellings (Tier 1–2)" : "Стартовые жилища существ (1–2 уровень)", state.StarterDwellings, Color.FromArgb(225, 232, 242));
        var chkStShrines  = AddCheck(en ? "Starter Magic Shrines (Level 1–2)" : "Стартовые святилища магии (1–2 уровень)", state.StarterShrines, Color.FromArgb(180, 220, 255));
        var chkStLearn    = AddCheck(en ? "Learning Stone (+XP for quick hero start)" : "Камень обучения (быстрый старт героя)", state.StarterLearningStone, Color.FromArgb(240, 225, 165));
        var chkStStables  = AddCheck(en ? "Stables (+400 weekly movement)" : "Конюшни (+400 очков хода на неделю)", state.StarterStables, Color.FromArgb(165, 240, 195));
        var chkStWindmill = AddCheck(en ? "Windmill (weekly resources)" : "Мельница (еженедельный ресурс)", state.StarterWindmill, Color.FromArgb(235, 220, 185));
        var chkStSmith    = AddCheck(en ? "Blacksmith or Trading Post" : "Кузница или Рынок (торговый пост)", state.StarterBlacksmithOrMarket, Color.FromArgb(215, 215, 225));
        var chkStSchool   = AddCheck(en ? "Skill School / Outdoor Conservatory" : "Школа навыков / Консерватория магии", state.StarterSkillSchool, Color.FromArgb(205, 190, 255));
        var chkStArt      = AddCheck(en ? "Starter Artifact (Treasure / Minor)" : "Стартовый артефакт (сокровище / малый)", state.StarterArtifact, Color.FromArgb(255, 200, 240));

        // Bottom OK / Reset buttons
        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 10),
            BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = new Button
        {
            Text = en ? "Apply" : "Применить",
            AutoSize = true,
            Padding = new Padding(14, 6, 14, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(46, 152, 82),
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
            DialogResult = DialogResult.OK
        };
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.Click += (_, _) =>
        {
            state.HasUnderground = chkUg.Checked;
            state.UndergroundStyle = (UndergroundStyle)Math.Clamp(cmbUgStyle.SelectedIndex, 0, 2);
            state.SeparateUndergroundSliders = chkSepUg.Checked;
            state.UgTreasurePercent = trkUgTreasure.Value;
            state.UgArtifactPercent = trkUgArtifacts.Value;
            state.UgGuardPercent = trkUgGuards.Value;
            state.UgDecorPercent = trkUgDecor.Value;
            state.EnablePortals = chkPortals.Checked;
            state.RandomizeBiomesAndLayout = chkRand.Checked;
            state.BiomeMatchedTowns = chkBiomeTowns.Checked;
            state.AntiStealGuards = chkAntiSteal.Checked;
            state.WanderingArmies = chkWander.Checked;
            state.PirateShips = chkPirates.Checked;
            state.EnableBossHeroes = chkBossHeroes.Checked;
            state.ExperimentalSchoolSkills = chkExpSkills.Checked;
            state.StarterWoodAndOre = chkStWoodOre.Checked;
            state.StarterGoldMine = chkStGold.Checked;
            state.StarterRareMines = chkStRare.Checked;
            state.StarterDwellings = chkStDwell.Checked;
            state.StarterShrines = chkStShrines.Checked;
            state.StarterLearningStone = chkStLearn.Checked;
            state.StarterStables = chkStStables.Checked;
            state.StarterWindmill = chkStWindmill.Checked;
            state.StarterBlacksmithOrMarket = chkStSmith.Checked;
            state.StarterSkillSchool = chkStSchool.Checked;
            state.StarterArtifact = chkStArt.Checked;
            state.TreasurePercent = trkTreasure.Value;
            state.ArtifactPercent = trkArtifacts.Value;
            state.GuardPercent = trkGuards.Value;
            state.ForestPercent = trkForests.Value;
            state.MountainPercent = trkMountains.Value;
            state.DecorPercent = trkDecor.Value;
            state.MicroBiomeCount = trkMicro.Value;
            state.NeutralTownsOverride = trkNeutral.Value;
        };

        var btnRandomize = new Button
        {
            Text = en ? "🎲 Random %" : "🎲 Случайные %",
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 128, 215),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        btnRandomize.FlatAppearance.BorderSize = 0;
        btnRandomize.Click += (_, _) =>
        {
            var r = Random.Shared;
            trkTreasure.Value = r.Next(80, 450);
            trkArtifacts.Value = r.Next(50, 500);
            trkGuards.Value = r.Next(65, 240);
            trkForests.Value = r.Next(40, 220);
            trkMountains.Value = r.Next(40, 220);
            trkDecor.Value = r.Next(50, 220);
            trkMicro.Value = r.Next(8, 36);
            if (chkUg.Checked && chkSepUg.Checked)
            {
                trkUgTreasure.Value = r.Next(90, 450);
                trkUgArtifacts.Value = r.Next(80, 500);
                trkUgGuards.Value = r.Next(75, 240);
                trkUgDecor.Value = r.Next(50, 220);
            }
        };

        var btnCancel = new Button
        {
            Text = en ? "Cancel" : "Отмена",
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 68, 84),
            ForeColor = Color.White,
            DialogResult = DialogResult.Cancel
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        var btnWeights = new Button
        {
            Text = en ? "Open spawn_weights.json" : "Открыть spawn_weights.json",
            AutoSize = true,
            Padding = new Padding(10, 6, 10, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(52, 68, 92),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        btnWeights.FlatAppearance.BorderColor = Color.FromArgb(85, 110, 145);
        btnWeights.Click += (_, _) =>
        {
            string wPath = Path.Combine(AppContext.BaseDirectory, "templates", "spawn_weights.json");
            if (!File.Exists(wPath))
                wPath = @"d:\Downloads\h4project\templates\spawn_weights.json";
            if (File.Exists(wPath))
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(wPath) { UseShellExecute = true });
            else
                MessageBox.Show(this, en ? $"File not found:\n{wPath}" : $"Файл не найден:\n{wPath}", "H4RMG Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        };

        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        bottom.Controls.Add(btnRandomize);
        bottom.Controls.Add(btnWeights);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}

public sealed class BalanceDialog : Form
{
    public BalanceOptions Result { get; private set; }

    public BalanceDialog(BalanceOptions current, H4Core.Maps.H4Language lang = H4Core.Maps.H4Language.Russian)
    {
        bool en = lang == H4Core.Maps.H4Language.English;
        Result = current;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en ? "Multiplayer Balance Options (Fair PvP)" : "Настройки баланса (Мультиплеер / PvP)";
        Size = new Size(700, 440);
        MinimumSize = new Size(560, 360);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16) };
        Controls.Add(scroll);

        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        scroll.Controls.Add(tbl);

        CheckBox AddChk(string text, bool check, Color color, int padLeft = 0)
        {
            var cb = new CheckBox
            {
                Text = text,
                AutoSize = true,
                Checked = check,
                ForeColor = color,
                Dock = DockStyle.Top,
                Margin = new Padding(padLeft, 5, 4, 5)
            };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(cb);
            return cb;
        }

        var lblMpBanner = new Label
        {
            Text = en
                ? "⚔ Multiplayer & Fair PvP Mode — designed for competitive matches between players.\nLeave OFF for wild, unpredictable singleplayer adventures."
                : "⚔ Режим для мультиплеера и честного PvP — уравнивает стартовые условия игроков.\nДля одиночной игры и дикого приключения оставьте выключенным.",
            AutoSize = true,
            ForeColor = Color.FromArgb(150, 210, 255),
            BackColor = Color.FromArgb(36, 46, 62),
            Padding = new Padding(10, 8, 10, 8),
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, 10)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(lblMpBanner);

        var chkMaster = AddChk(en ? "Enforce Multiplayer Symmetry & Balance (off = wild adventure)" : "Включить мультиплеерный баланс (выкл. = дикое приключение)", current.EnforceBalance, Color.FromArgb(245, 210, 130));
        var chkTowns = AddChk(en ? "• Mirrored neutral town count" : "• Зеркальное количество нейтральных городов", current.MirrorNeutralTowns, Color.FromArgb(205, 212, 224), 16);
        var chkMicro = AddChk(en ? "• Equal mini-biomes per zone" : "• Равное количество мини-биомов по зонам", current.BalanceMicroBiomes, Color.FromArgb(205, 212, 224), 16);
        var chkPower = AddChk(en ? "• Equal power-ups & buildings" : "• Равное количество бонусов и усилений", current.BalancePowerUps, Color.FromArgb(205, 212, 224), 16);
        var chkLoot  = AddChk(en ? "• Equal artifact & resource budget" : "• Равный бюджет артефактов и ресурсов", current.BalanceArtifactsAndResources, Color.FromArgb(205, 212, 224), 16);
        var chkSpells = AddChk(en
            ? "• Ban imba PvP spells (Hypnotize, Berserk, Town Gate, Phantom Image, Vampiric Touch, Mass Slow, Phoenix...)"
            : "• Запретить имба-заклинания (Гипноз, Берсерк, Городской портал, Фантом, Вампиризм, Масс. замедление, Феникс...)",
            current.BanImbaSpells, Color.FromArgb(255, 195, 155), 16);

        void SyncEnabled()
        {
            bool on = chkMaster.Checked;
            // Keep Enabled = true because WinForms ignores ForeColor on disabled CheckBoxes
            // (rendering dark-gray/black text on our dark background). Use AutoCheck + readable muted ForeColor instead!
            Color c = on ? Color.FromArgb(240, 244, 250) : Color.FromArgb(150, 162, 182);
            foreach (var sub in new[] { chkTowns, chkMicro, chkPower, chkLoot, chkSpells })
            {
                sub.AutoCheck = on;
                sub.ForeColor = c;
                sub.Cursor = on ? Cursors.Hand : Cursors.Default;
            }
        }
        chkMaster.CheckedChanged += (_, _) => SyncEnabled();
        SyncEnabled();

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 10),
            BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = new Button
        {
            Text = en ? "Apply" : "Применить",
            AutoSize = true,
            Padding = new Padding(14, 6, 14, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(46, 152, 82),
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
            DialogResult = DialogResult.OK
        };
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.Click += (_, _) =>
        {
            Result = new BalanceOptions(
                EnforceBalance: chkMaster.Checked,
                MirrorNeutralTowns: chkTowns.Checked,
                BalanceMicroBiomes: chkMicro.Checked,
                BalancePowerUps: chkPower.Checked,
                BalanceArtifactsAndResources: chkLoot.Checked,
                BanImbaSpells: chkSpells.Checked);
        };

        var btnCancel = new Button
        {
            Text = en ? "Cancel" : "Отмена",
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 68, 84),
            ForeColor = Color.White,
            DialogResult = DialogResult.Cancel
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}

public sealed class AlliancesState
{
    public int[] TeamIds { get; set; } = [1, 2, 3, 4, 5, 6]; // Default FFA
    public bool[] CanBeHuman { get; set; } = [true, true, true, true, true, true];

    /// <summary>
    /// Ensures the active playerCount slice always has at least 2 distinct teams
    /// and at least 1 Human-playable slot (prevents instant-win or all-AI maps when
    /// switching player count after editing alliances).
    /// </summary>
    public void EnsureValid(int playerCount)
    {
        int n = Math.Clamp(playerCount, 2, 6);
        bool anyHuman = false;
        var distinctTeams = new HashSet<int>();
        for (int i = 0; i < n; i++)
        {
            if (TeamIds[i] < 1 || TeamIds[i] > n) TeamIds[i] = i + 1;
            distinctTeams.Add(TeamIds[i]);
            if (CanBeHuman[i]) anyHuman = true;
        }
        if (!anyHuman) CanBeHuman[0] = true;
        if (distinctTeams.Count < 2)
            TeamIds[n - 1] = TeamIds[0] == 1 ? 2 : 1;
    }

    public CustomAllianceConfig ToConfig() => new((int[])TeamIds.Clone(), (bool[])CanBeHuman.Clone());

    public string FormatSummary(int playerCount, bool en)
    {
        int n = Math.Clamp(playerCount, 2, 6);
        var groups = Enumerable.Range(0, n)
            .GroupBy(i => TeamIds[i])
            .OrderBy(g => g.Key)
            .Select(g => g.Count())
            .ToList();
        if (groups.Count == n)
            return "FFA";
        string shape = string.Join("v", groups);
        return en ? $"Teams: {shape}" : $"Союзы: {shape}";
    }
}

/// <summary>
/// Flexible Teams & Alliances dialog supporting any 2..6 player alliance combination (FFA, 2v2, 2v3, 1v4, 2v2v2, etc.)
/// plus per-player Human/AI vs AI-only control!
/// </summary>
public sealed class AlliancesDialog : Form
{
    public AlliancesDialog(AlliancesState state, int playerCount, H4Core.Maps.H4Language lang = H4Core.Maps.H4Language.Russian)
    {
        bool en = lang == H4Core.Maps.H4Language.English;
        int n = Math.Clamp(playerCount, 2, 6);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en ? $"Teams & Alliances ({n} Players)" : $"Союзы и команды ({n} игр.)";
        Size = new Size(560, 440);
        MinimumSize = new Size(460, 360);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 3,
            AutoScroll = true
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34f));
        Controls.Add(root);

        var presetsBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(12, 10, 12, 6),
            BackColor = Color.FromArgb(26, 30, 39)
        };
        Controls.Add(presetsBar);

        (string Ru, string En, Color Swatch)[] players =
        [
            ("Красный",    "Red",    Color.FromArgb(235, 85, 85)),
            ("Синий",      "Blue",   Color.FromArgb(95, 165, 255)),
            ("Зелёный",    "Green",  Color.FromArgb(95, 215, 115)),
            ("Оранжевый",  "Orange", Color.FromArgb(250, 170, 70)),
            ("Фиолетовый", "Purple", Color.FromArgb(195, 125, 245)),
            ("Бирюзовый",  "Teal",   Color.FromArgb(80, 215, 215))
        ];

        var teamCombos = new ComboBox[n];
        var ctrlCombos = new ComboBox[n];

        int row = 0;
        void AddColHdr(string txt, int col)
        {
            var l = new Label { Text = txt, AutoSize = true, ForeColor = Color.FromArgb(245, 200, 95), Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold), Margin = new Padding(4, 2, 4, 8) };
            root.Controls.Add(l, col, row);
        }
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        AddColHdr(en ? "Player" : "Игрок", 0);
        AddColHdr(en ? "Alliance / Team" : "Команда / Союз", 1);
        AddColHdr(en ? "Control" : "Управление", 2);
        row++;

        for (int i = 0; i < n; i++)
        {
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var lbl = new Label
            {
                Text = $"■  {(en ? players[i].En : players[i].Ru)}",
                AutoSize = true,
                ForeColor = players[i].Swatch,
                Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 6, 4, 6)
            };

            var cmbTeam = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(44, 50, 62),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 4, 8, 4)
            };
            for (int t = 1; t <= n; t++)
                cmbTeam.Items.Add(en ? $"Team {t}" : $"Команда {t}");
            cmbTeam.SelectedIndex = Math.Clamp(state.TeamIds[i] - 1, 0, n - 1);
            teamCombos[i] = cmbTeam;

            var cmbCtrl = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(44, 50, 62),
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 4, 4, 4)
            };
            cmbCtrl.Items.AddRange(en
                ? new object[] { "Human or AI", "AI Only" }
                : new object[] { "Человек или ИИ", "Только ИИ" });
            cmbCtrl.SelectedIndex = state.CanBeHuman[i] ? 0 : 1;
            ctrlCombos[i] = cmbCtrl;

            root.Controls.Add(lbl, 0, row);
            root.Controls.Add(cmbTeam, 1, row);
            root.Controls.Add(cmbCtrl, 2, row);
            row++;
        }

        Button MakePresetBtn(string text, Action onClick)
        {
            var b = new Button
            {
                Text = text,
                AutoSize = true,
                Padding = new Padding(8, 4, 8, 4),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 64, 84),
                ForeColor = Color.White,
                Margin = new Padding(0, 0, 6, 0),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderColor = Color.FromArgb(80, 96, 120);
            b.Click += (_, _) => onClick();
            return b;
        }

        presetsBar.Controls.Add(MakePresetBtn("FFA", () =>
        {
            for (int i = 0; i < n; i++) { teamCombos[i].SelectedIndex = i; ctrlCombos[i].SelectedIndex = 0; }
        }));
        presetsBar.Controls.Add(MakePresetBtn(en ? "Split 2 Teams" : "Пополам", () =>
        {
            int halfP = (n + 1) / 2;
            for (int i = 0; i < n; i++) { teamCombos[i].SelectedIndex = i < halfP ? 0 : 1; ctrlCombos[i].SelectedIndex = 0; }
        }));
        presetsBar.Controls.Add(MakePresetBtn(en ? "1 vs All" : "1 против всех", () =>
        {
            for (int i = 0; i < n; i++) { teamCombos[i].SelectedIndex = i == 0 ? 0 : 1; ctrlCombos[i].SelectedIndex = i == 0 ? 0 : 1; }
        }));
        if (n >= 4)
        {
            presetsBar.Controls.Add(MakePresetBtn(en ? "Pairs" : "Парами", () =>
            {
                for (int i = 0; i < n; i++) { teamCombos[i].SelectedIndex = i / 2; ctrlCombos[i].SelectedIndex = 0; }
            }));
        }

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 10),
            BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = new Button
        {
            Text = en ? "Apply" : "Применить",
            AutoSize = true,
            Padding = new Padding(14, 6, 14, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(46, 152, 82),
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold)
        };
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.Click += (_, _) =>
        {
            var distinctTeams = new HashSet<int>();
            bool anyHuman = false;
            for (int i = 0; i < n; i++)
            {
                distinctTeams.Add(teamCombos[i].SelectedIndex + 1);
                if (ctrlCombos[i].SelectedIndex == 0) anyHuman = true;
            }
            if (distinctTeams.Count < 2)
            {
                MessageBox.Show(this,
                    en ? "At least 2 different teams are required, otherwise the map ends in instant victory on Day 1."
                       : "Нужно минимум 2 разные команды — иначе карта завершится мгновенной победой в 1-й день.",
                    en ? "Invalid Alliances" : "Некорректные союзы",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!anyHuman)
            {
                MessageBox.Show(this,
                    en ? "At least 1 player must allow Human control ('Human or AI'), otherwise the map cannot be started by a player."
                       : "Хотя бы один игрок должен допускать управление человеком («Человек или ИИ»), иначе карту нельзя запустить.",
                    en ? "Invalid Player Control" : "Нет игрока-человека",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                state.TeamIds[i] = teamCombos[i].SelectedIndex + 1;
                state.CanBeHuman[i] = ctrlCombos[i].SelectedIndex == 0;
            }
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = new Button
        {
            Text = en ? "Cancel" : "Отмена",
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 68, 84),
            ForeColor = Color.White,
            DialogResult = DialogResult.Cancel
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}

public sealed class ScriptsState
{
    public bool EnableAiWeeklyResources { get; set; } = true;
    public bool EnableArtifactBuyerShop { get; set; } = true;
    public bool EnableRandomEvents { get; set; } = true;
    public bool EnableWorldWeeks { get; set; } = true;
    public int RandomEventCount { get; set; } = 3;
    public bool EvPandorasBoxes { get; set; } = true;
    public bool EvLivingDecor { get; set; } = true;
    public bool EvRoadside { get; set; } = true;
    public bool EvSeerMiniQuests { get; set; } = true;
    public bool EvCourierAndPass { get; set; } = true;
    public DynamicVictoryMode VictoryMode { get; set; } = DynamicVictoryMode.AutoSurprise;

    public RandomEventOptions ToRandomEventOptions() => new(
        TotalEvents: RandomEventCount,
        EnablePandorasBoxes: EvPandorasBoxes,
        EnableLivingDecor: EvLivingDecor,
        EnableRoadsideEncounters: EvRoadside,
        EnableSeerMiniQuests: EvSeerMiniQuests,
        EnableCourierAndTimedPass: EvCourierAndPass
    );
}

/// <summary>
/// Dedicated HiDPI dialog for Map Scripts (AI Boost Timed Events from RMGScripts.c + Artifact Buyer Quest Huts).
/// </summary>
public sealed class ScriptsDialog : Form
{
    public ScriptsDialog(ScriptsState state, H4Core.Maps.H4Language lang = H4Core.Maps.H4Language.English)
    {
        bool en = lang == H4Core.Maps.H4Language.English;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en ? "Map Scripts (AI Boost, Artifact Shop & RPG Events)" : "Скрипты карты (ИИ, Лавка артефактов и RPG-события)";
        Size = new Size(760, 620);
        MinimumSize = new Size(580, 480);
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(16) };
        Controls.Add(scroll);

        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1
        };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        scroll.Controls.Add(tbl);

        var hdr = new Label
        {
            Text = en ? "AI Boost Scripts (from RMGScripts.c, AI players only)" : "Скрипты усиления ИИ (по мотивам RMGScripts.c, только для ИИ)",
            AutoSize = true,
            ForeColor = Color.FromArgb(245, 200, 95),
            Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
            Margin = new Padding(2, 2, 2, 10)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(hdr);

        var chkAiRes = new CheckBox
        {
            Text = en
                ? "Weekly AI Resources (Day 15: +2500 Gold, +3 Wood/Ore; Month 2: +6500 Gold, +7 Wood/Ore & +2 Rare)"
                : "Еженедельные ресурсы для ИИ (с 15 дня: +2500 зол., +3 дер./руды; со 2-го мес.: +6500 зол., +7 дер./руды и +2 редких)",
            AutoSize = true,
            Checked = state.EnableAiWeeklyResources,
            ForeColor = Color.FromArgb(235, 242, 250),
            Margin = new Padding(4, 6, 4, 6)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(chkAiRes);

        var note = new Label
        {
            Text = en
                ? "Triggers for AI players only (HumanAiFlags = AI).\nHuman players never receive these bonuses. Works in both WoW and Equilibris 3.51."
                : "Срабатывает только для компьютерных игроков (HumanAiFlags = AI).\nИгроки-люди эти бонусы не получают. Работает и в WoW, и в Equilibris 3.51.",
            AutoSize = true,
            ForeColor = Color.FromArgb(165, 180, 205),
            Font = new Font(Font.FontFamily, 8.8f),
            Margin = new Padding(22, 2, 4, 16)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(note);

        var hdrShop = new Label
        {
            Text = en ? "Artifact Buyer Shop (Repeatable Seer's Hut)" : "Лавка скупщика артефактов (многоразовая Хижина провидца)",
            AutoSize = true,
            ForeColor = Color.FromArgb(120, 220, 175),
            Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
            Margin = new Padding(2, 8, 2, 8)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(hdrShop);

        var chkShop = new CheckBox
        {
            Text = en
                ? "Spawn Artifact Buyer Shops (1 near each starting town + central treasure zone)"
                : "Размещать Лавки скупщика артефактов (у каждого старта + в центре карты)",
            AutoSize = true,
            Checked = state.EnableArtifactBuyerShop,
            ForeColor = Color.FromArgb(235, 242, 250),
            Margin = new Padding(4, 4, 4, 6)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(chkShop);

        var noteShop = new Label
        {
            Text = en
                ? "Asks whether to sell ALL eligible artifacts at once (Yes) or choose artifact by artifact with exact gold prices (No).\nPrices are loaded from templates/artifact_prices.json (Potion 75, Item 100, Wand/Treasure 300, Minor 500, Major 2000, Relic 10000; Grail = 0)."
                : "Сначала спрашивает, продать ли ВСЕ подходящие артефакты скопом (Да), либо предлагает каждый поштучно с указанием цены (Нет).\nЦены берутся из файла templates/artifact_prices.json (зелья 75, предметы 100, жезлы/сокровища 300, малые 500, великие 2000, реликвии 10000; Грааль = 0).",
            AutoSize = true,
            ForeColor = Color.FromArgb(165, 180, 205),
            Font = new Font(Font.FontFamily, 8.8f),
            Margin = new Padding(22, 2, 4, 10)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(noteShop);

        var btnEditPrices = new Button
        {
            Text = en ? "Open artifact_prices.json" : "Открыть artifact_prices.json",
            AutoSize = true,
            Padding = new Padding(10, 5, 10, 5),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(52, 68, 92),
            ForeColor = Color.White,
            Margin = new Padding(22, 2, 4, 12),
            Cursor = Cursors.Hand
        };
        btnEditPrices.FlatAppearance.BorderColor = Color.FromArgb(85, 110, 145);
        btnEditPrices.Click += (_, _) =>
        {
            string pricePath = Path.Combine(AppContext.BaseDirectory, "templates", "artifact_prices.json");
            if (!File.Exists(pricePath))
                pricePath = @"d:\Downloads\h4project\templates\artifact_prices.json";
            if (File.Exists(pricePath))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(pricePath) { UseShellExecute = true });
            }
            else
            {
                MessageBox.Show(this,
                    en ? $"Price file not found:\n{pricePath}" : $"Файл цен не найден:\n{pricePath}",
                    "H4RMG Studio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(btnEditPrices);

        var chkRandomEv = new CheckBox
        {
            Text = en
                ? "Enable Random RPG Events & Surprises"
                : "Включить случайные RPG-события и сюрпризы",
            AutoSize = true,
            Checked = state.EnableRandomEvents,
            ForeColor = Color.FromArgb(235, 242, 250),
            Margin = new Padding(4, 6, 4, 4)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(chkRandomEv);

        // Slider for total random events per map (0..15, default 3!)
        var evSliderRow = new TableLayoutPanel { AutoSize = true, ColumnCount = 3, RowCount = 1, Dock = DockStyle.Fill, Margin = new Padding(22, 2, 4, 4) };
        evSliderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        evSliderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        evSliderRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var lblEvCnt = new Label { Text = en ? "Random Events per Map:" : "Случайных событий на карту:", AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, ForeColor = Color.FromArgb(200, 225, 250), Margin = new Padding(0, 6, 8, 0) };
        var trkEvCnt = new TrackBar { Minimum = 0, Maximum = 15, Value = Math.Clamp(state.RandomEventCount, 0, 15), TickFrequency = 1, AutoSize = true, Dock = DockStyle.Fill };
        var valEvCnt = new Label { Text = $"{trkEvCnt.Value}", AutoSize = true, TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill, ForeColor = Color.Gold, Font = new Font(Font.FontFamily, 10f, FontStyle.Bold), Margin = new Padding(8, 6, 4, 0) };
        trkEvCnt.ValueChanged += (_, _) => valEvCnt.Text = $"{trkEvCnt.Value}";
        evSliderRow.Controls.Add(lblEvCnt, 0, 0);
        evSliderRow.Controls.Add(trkEvCnt, 1, 0);
        evSliderRow.Controls.Add(valEvCnt, 2, 0);
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(evSliderRow);

        CheckBox AddEvSubCheck(string text, bool isChecked)
        {
            var cb = new CheckBox
            {
                Text = text,
                AutoSize = true,
                Checked = isChecked,
                ForeColor = Color.FromArgb(195, 212, 232),
                Margin = new Padding(24, 1, 4, 2)
            };
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.Controls.Add(cb);
            return cb;
        }

        var chkEvPandora = AddEvSubCheck(en ? "Pandora's Boxes (treasure, artifact, ambush, gamble, hero buff)" : "Шкатулки Пандоры (сокровище, артефакт, засада, сделка, бафф)", state.EvPandorasBoxes);
        var chkEvDecor   = AddEvSubCheck(en ? "Living Decorations (bones, gargoyle columns, farm raid, mushrooms, geysers)" : "Живые декорации (кости, колонны гаргулий, ферма, грибы, гейзеры)", state.EvLivingDecor);
        var chkEvRoad    = AddEvSubCheck(en ? "Roadside Encounters (hermit, highwaymen, altar, assassins, festival)" : "Дорожные встречи (отшельник, разбойники, алтарь, ассасины, ярмарка)", state.EvRoadside);
        var chkEvSeer    = AddEvSubCheck(en ? "Seer's Hut Mini-Quests (Alchemist exchange + Bounty Hunter contract)" : "Мини-квесты в Хижинах Провидцев (Алхимик + Охотник за головами)", state.EvSeerMiniQuests);
        var chkEvCourier = AddEvSubCheck(en ? "Organic Bomb Backdoors / Blocked-Pass Blasts (0–2 situational) & World Courier" : "Взрывные чёрные ходы / расчистка завалов (0–2 по ситуации) и депеша гонца", state.EvCourierAndPass);

        var chkWorldWeeks = new CheckBox
        {
            Text = en
                ? "Living World Events ('Month / Week of Gold Rush, Rich Harvest, Arcane Convergence, Dark Eclipse...')"
                : "Живые мировые события («Месяц / Неделя Золотой лихорадки, Урожая, Прилива, Затмения...»)",
            AutoSize = true,
            Checked = state.EnableWorldWeeks,
            ForeColor = Color.FromArgb(170, 235, 195),
            Margin = new Padding(4, 8, 4, 4)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(chkWorldWeeks);

        void SyncEvEnabled()
        {
            bool on = chkRandomEv.Checked;
            trkEvCnt.Enabled = on;
            chkEvPandora.Enabled = on;
            chkEvDecor.Enabled = on;
            chkEvRoad.Enabled = on;
            chkEvSeer.Enabled = on;
            chkEvCourier.Enabled = on;
        }
        SyncEvEnabled();
        chkRandomEv.CheckedChanged += (_, _) => SyncEvEnabled();

        var lblVc = new Label
        {
            Text = en ? "Dynamic Victory Condition (Month 2):" : "Динамическое условие победы (2-й месяц):",
            AutoSize = true,
            ForeColor = Color.FromArgb(245, 200, 95),
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
            Margin = new Padding(4, 10, 4, 4)
        };
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(lblVc);

        var cmbVc = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(44, 50, 62),
            ForeColor = Color.White,
            Width = 460,
            Margin = new Padding(22, 2, 4, 12)
        };
        cmbVc.Items.AddRange(en
            ? new object[]
            {
                "Auto-Surprise (~28% chance: Grail, Central Citadel, or Central Boss)",
                "Always Grail (find via Gold Obelisks & dig up)",
                "Always Central Citadel (conquer Citadel of Eternity)",
                "Always Legendary Boss (defeat Boss Legion in map center)",
                "Classic Only (no dynamic victory script)"
            }
            : new object[]
            {
                "Авто-сюрприз (~28% шанс: Грааль, Цитадель Вечности или Главный Босс)",
                "Всегда Грааль (найти по золотым обелискам и выкопать)",
                "Всегда Цитадель Вечности (захватить центральный замок)",
                "Всегда Главный Босс (одолеть легион босса в центре карты)",
                "Только классика (без смены условия победы)"
            });
        cmbVc.SelectedIndex = Math.Clamp((int)state.VictoryMode, 0, cmbVc.Items.Count - 1);
        tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        tbl.Controls.Add(cmbVc);

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(12, 8, 12, 10),
            BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = new Button
        {
            Text = en ? "Apply" : "Применить",
            AutoSize = true,
            Padding = new Padding(14, 6, 14, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(46, 152, 82),
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
            DialogResult = DialogResult.OK
        };
        btnOk.FlatAppearance.BorderSize = 0;
        btnOk.Click += (_, _) =>
        {
            state.EnableAiWeeklyResources = chkAiRes.Checked;
            state.EnableArtifactBuyerShop = chkShop.Checked;
            state.EnableRandomEvents = chkRandomEv.Checked;
            state.EnableWorldWeeks = chkWorldWeeks.Checked;
            state.RandomEventCount = trkEvCnt.Value;
            state.EvPandorasBoxes = chkEvPandora.Checked;
            state.EvLivingDecor = chkEvDecor.Checked;
            state.EvRoadside = chkEvRoad.Checked;
            state.EvSeerMiniQuests = chkEvSeer.Checked;
            state.EvCourierAndPass = chkEvCourier.Checked;
            state.VictoryMode = (DynamicVictoryMode)Math.Clamp(cmbVc.SelectedIndex, 0, 4);
        };

        var btnCancel = new Button
        {
            Text = en ? "Cancel" : "Отмена",
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 68, 84),
            ForeColor = Color.White,
            DialogResult = DialogResult.Cancel
        };
        btnCancel.FlatAppearance.BorderSize = 0;

        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
