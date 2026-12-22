using System.Diagnostics;
using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Engine;
using H4Rmg.Templates;

namespace H4RmgGui;

/// <summary>
/// Clean, uncluttered HiDPI (PerMonitorV2) WinForms main window.
/// Detailed sliders and balance checkboxes live in dedicated popup dialogs so the main screen stays spacious!
/// </summary>
public sealed class MainForm : Form
{
    public const string AppVersion = "v1.21";
    private readonly ComboBox _cmbLanguage;
    private readonly ComboBox _cmbProfile;
    private readonly TextBox _txtDataDir;
    private readonly TextBox _txtOutDir;
    private readonly ComboBox _cmbPlayerCount;
    private readonly ComboBox _cmbTemplate;
    private readonly Button _btnAlliances;
    private readonly ComboBox _cmbMapSize;
    private readonly ComboBox _cmbGeography;
    private readonly NumericUpDown _numSeed;
    private readonly TextBox _txtTitle;
    private readonly Label _lblSummary;
    private readonly Button _btnFineTune;
    private readonly Button _btnBiomes;
    private readonly Button _btnArtifacts;
    private readonly Button _btnBuildings;
    private readonly Button _btnBalance;
    private readonly Button _btnScripts;
    private readonly Button _btnGenerate;
    private readonly Button _btnSave;
    private readonly Button _btnLayerSurface;
    private readonly Button _btnLayerUnderground;
    private readonly PictureBox _picPreview;
    private readonly Label _lblStats;
    private readonly Label _lblLegend;

    private readonly Dictionary<string, RmgTemplate> _builtIns = RmgTemplates.GetAllBuiltInTemplates();
    private readonly List<(Control Ctrl, string Ru, string En)> _i18nControls = new();
    private readonly FineTuningState _tuning = new();
    private readonly ScriptsState _scripts = new();
    private readonly AlliancesState _alliances = new();
    private BalanceOptions _balance = new();
    private HashSet<string>? _enabledBaseBiomeIds;
    private HashSet<string>? _enabledMicroBiomeIds;
    private HashSet<int>? _allowedArtifactIds;
    private HashSet<string>? _enabledBuildings;
    private RmgTemplate? _customLoadedTemplate;
    private RmgGenerationResult? _lastResult;
    private H4GameDatabase? _cachedDb;
    private string? _cachedDbKey;

    private static readonly string DefaultEquiDir = @"D:\games\HoMM 4+equilibris";
    private static readonly string DefaultCompDir = @"D:\games\HoMM 4 Complete";
    private string _equiDataDir = Path.Combine(DefaultEquiDir, "Data");
    private string _equiOutDir = Path.Combine(DefaultEquiDir, "maps");
    private string _compDataDir = Path.Combine(DefaultCompDir, "Data");
    private string _compOutDir = Path.Combine(DefaultCompDir, "maps");
    private bool _loadingPrefs = true;
    private static readonly string DefaultTemplatesDir =
        Directory.Exists(Path.Combine(AppContext.BaseDirectory, "templates"))
            ? Path.Combine(AppContext.BaseDirectory, "templates")
            : @"d:\Downloads\h4project\templates";

    public MainForm()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);

        Text = $"H4RMG Studio {AppVersion} — Генератор карт Heroes IV / Equilibris 3.51";
        Size = new Size(1280, 820);
        MinimumSize = new Size(980, 660);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(26, 30, 38);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.FromArgb(20, 24, 32)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        Controls.Add(root);

        // === LEFT PANEL: Clean Essentials + Sub-Dialog Buttons ===
        var leftScroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(30, 35, 45)
        };
        root.Controls.Add(leftScroll, 0, 0);

        var form = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            Padding = new Padding(4)
        };
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));
        form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
        leftScroll.Controls.Add(form);

        int row = 0;
        void AddHeader(string ru, string en)
        {
            var lbl = new Label
            {
                Text = ru,
                AutoSize = true,
                Dock = DockStyle.Fill,
                Margin = new Padding(2, row == 0 ? 2 : 14, 2, 6),
                Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 200, 95)
            };
            _i18nControls.Add((lbl, ru, en));
            form.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            form.Controls.Add(lbl, 0, row);
            form.SetColumnSpan(lbl, 2);
            row++;
        }

        void AddField(string ru, string en, Control ctrl)
        {
            var lbl = new Label
            {
                Text = ru,
                AutoSize = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(3, 5, 6, 5),
                ForeColor = Color.FromArgb(205, 212, 224)
            };
            _i18nControls.Add((lbl, ru, en));
            ctrl.Dock = DockStyle.Fill;
            ctrl.Margin = new Padding(2, 4, 2, 4);
            form.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            form.Controls.Add(lbl, 0, row);
            form.Controls.Add(ctrl, 1, row);
            row++;
        }

        void AddFullRow(Control ctrl, int topMargin = 5, int bottomMargin = 5)
        {
            ctrl.Dock = DockStyle.Fill;
            ctrl.Margin = new Padding(2, topMargin, 2, bottomMargin);
            form.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            form.Controls.Add(ctrl, 0, row);
            form.SetColumnSpan(ctrl, 2);
            row++;
        }

        // 1. Game Profile & Language
        AddHeader("1. Версия игры, язык и папки", "1. Game Version, Language & Folders");

        _cmbLanguage = CreateCombo();
        _cmbLanguage.Items.AddRange(["Русский (RU)", "English (EN)"]);
        _cmbLanguage.SelectedIndex = 1; // Default to English!
        AddField("Язык / Language:", "Language:", _cmbLanguage);

        _cmbProfile = CreateCombo();
        _cmbProfile.Items.AddRange(["Equilibris 3.51", "HoMM 4 Complete (WoW)"]);
        _cmbProfile.SelectedIndex = 0;
        _cmbProfile.SelectedIndexChanged += (_, _) => OnProfileChanged();
        AddField("Версия игры:", "Game Profile:", _cmbProfile);

        _txtDataDir = CreateTextBox(_equiDataDir);
        _txtDataDir.Leave += (_, _) => { SyncActiveProfileFoldersFromUi(); SaveAllPreferences(); };
        AddField("Папка Data:", "Data Folder:", WrapWithButton(_txtDataDir, "...", () => BrowseFolder(_txtDataDir)));

        _txtOutDir = CreateTextBox(_equiOutDir);
        _txtOutDir.Leave += (_, _) => { SyncActiveProfileFoldersFromUi(); SaveAllPreferences(); };
        AddField("Сохранять в:", "Save Maps To:", WrapWithButton(_txtOutDir, "...", () => BrowseFolder(_txtOutDir)));

        // 2. Map & Geography
        AddHeader("2. Игроки, география и параметры карты", "2. Players, Geography & Map Settings");

        _cmbPlayerCount = CreateCombo();
        _cmbPlayerCount.Items.AddRange([
            "2 игрока",
            "3 игрока",
            "4 игрока",
            "5 игроков",
            "6 игроков"
        ]);
        _cmbPlayerCount.SelectedIndex = 2; // Default 4 players
        AddField("Игроки:", "Players:", _cmbPlayerCount);

        _cmbGeography = CreateCombo();
        _cmbGeography.Items.AddRange([
            "InlandLakes — Континент + озёра и реки",
            "OneBigIsland — 1 большой остров в океане",
            "FourIslands — Острова игроков + атолл + верфи",
            "TwoContinents — 2 материка + пролив",
            "HighlandLake — Горное озеро + 4 реки"
        ]);
        _cmbGeography.SelectedIndex = 0;
        AddField("География:", "Geography:", _cmbGeography);

        _cmbTemplate = CreateCombo();
        _cmbTemplate.SelectedIndexChanged += (_, _) => OnTemplateChanged();
        AddField("Стиль зон:", "Zone Style:", _cmbTemplate);

        _btnAlliances = CreateActionButton("🤝  FFA (каждый сам за себя)  —  Настроить...", OpenAlliances);
        _btnAlliances.Padding = new Padding(8, 4, 8, 4);
        AddField("Союзы:", "Alliances:", _btnAlliances);

        _cmbMapSize = CreateCombo();
        _cmbMapSize.Items.AddRange(["Small (76x76)", "Medium (152x152)", "Large (228x228)", "ExtraLarge (304x304)"]);
        _cmbMapSize.SelectedIndex = 2; // Default Large (user-controlled, never reset!)
        AddField("Размер:", "Map Size:", _cmbMapSize);

        _cmbPlayerCount.SelectedIndexChanged += (_, _) =>
        {
            UpdateAlliancesButtonText();
            OnTemplateChanged();
        };
        _cmbGeography.SelectedIndexChanged += (_, _) => OnTemplateChanged();

        // Randomize startup sliders into a fun adventure range on every launch!
        {
            var r = Random.Shared;
            _tuning.TreasurePercent = r.Next(16, 53) * 5;  // 80..260%
            _tuning.ArtifactPercent = r.Next(16, 53) * 5;  // 80..260%
            _tuning.GuardPercent    = r.Next(16, 38) * 5;  // 80..185%
            _tuning.ForestPercent   = r.Next(14, 34) * 5;  // 70..165%
            _tuning.MountainPercent = r.Next(14, 34) * 5;  // 70..165%
            _tuning.DecorPercent    = r.Next(16, 36) * 5;  // 80..175%
            _tuning.MicroBiomeCount = r.Next(10, 25);      // 10..24
        }

        _numSeed = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 9999999,
            Value = Random.Shared.Next(1, 999999),
            BackColor = Color.FromArgb(44, 50, 62),
            ForeColor = Color.White
        };
        AddField("Seed (зерно):", "Seed:", WrapWithButton(_numSeed, "🎲", () => _numSeed.Value = Random.Shared.Next(1, 999999)));

        _txtTitle = CreateTextBox("");
        AddField("Название:", "Map Title:", _txtTitle);

        // 3. Dedicated Sub-Dialogs (keeps main window clean!)
        AddHeader("3. Дополнительные настройки", "3. Advanced Settings");

        _btnFineTune = CreateActionButton("⚙  Тонкая настройка (леса, горы, ресурсы, артефакты)...", OpenFineTuning);
        _btnFineTune.Padding = new Padding(10, 7, 10, 7);
        AddFullRow(_btnFineTune, 4, 3);

        _btnBiomes = CreateActionButton("🌿  Биомы и мини-биомы (настройка и описания)...", OpenBiomes);
        _btnBiomes.Padding = new Padding(10, 7, 10, 7);
        AddFullRow(_btnBiomes, 2, 3);

        _btnArtifacts = CreateActionButton("💎  Артефакты (чёрный список / разблокировать сюжетные)...", OpenArtifacts);
        _btnArtifacts.Padding = new Padding(10, 7, 10, 7);
        AddFullRow(_btnArtifacts, 2, 3);

        _btnBuildings = CreateActionButton("🏛  Здания, шахты, банки и жилища (113 объектов)...", OpenBuildings);
        _btnBuildings.Padding = new Padding(10, 7, 10, 7);
        AddFullRow(_btnBuildings, 2, 3);

        _btnBalance = CreateActionButton("⚖  Настройки баланса (приключение / зеркальный баланс)...", OpenBalance);
        _btnBalance.Padding = new Padding(10, 7, 10, 7);
        AddFullRow(_btnBalance, 2, 3);

        _btnScripts = CreateActionButton("📜  Скрипты карты (усиление ИИ, события)...", OpenScripts);
        _btnScripts.Padding = new Padding(10, 7, 10, 7);
        AddFullRow(_btnScripts, 2, 4);

        _lblSummary = new Label
        {
            AutoSize = true,
            ForeColor = Color.FromArgb(165, 185, 210),
            Font = new Font(Font.FontFamily, 8.5f),
            Margin = new Padding(4, 2, 4, 8)
        };
        AddFullRow(_lblSummary, 2, 6);

        // 4. Primary Actions
        _btnGenerate = new Button
        {
            Text = "Сгенерировать превью",
            AutoSize = true,
            Padding = new Padding(10, 10, 10, 10),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(48, 128, 215),
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 10.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        _btnGenerate.FlatAppearance.BorderSize = 0;
        _btnGenerate.Click += (_, _) => GeneratePreview();
        AddFullRow(_btnGenerate, 8, 4);

        _btnSave = new Button
        {
            Text = "Сохранить .h4c в maps",
            AutoSize = true,
            Padding = new Padding(8, 8, 8, 8),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(46, 152, 82),
            ForeColor = Color.White,
            Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold),
            Enabled = false,
            Cursor = Cursors.Hand
        };
        _btnSave.FlatAppearance.BorderSize = 0;
        _btnSave.Click += (_, _) => SaveCurrentMap();

        var btnOpenOut = CreateActionButton("Open Folder", () =>
        {
            string dir = _txtOutDir.Text.Trim();
            if (Directory.Exists(dir))
                Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
        });
        _i18nControls.Add((btnOpenOut, "Открыть папку", "Open Folder"));

        var saveRow = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill };
        saveRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64f));
        saveRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36f));
        _btnSave.Dock = DockStyle.Fill;
        btnOpenOut.Dock = DockStyle.Fill;
        _btnSave.Margin = new Padding(0, 0, 4, 0);
        btnOpenOut.Margin = new Padding(4, 0, 0, 0);
        saveRow.Controls.Add(_btnSave, 0, 0);
        saveRow.Controls.Add(btnOpenOut, 1, 0);
        AddFullRow(saveRow, 4, 8);

        // === RIGHT PANEL: Square 2D Preview ===
        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(10),
            BackColor = Color.FromArgb(20, 24, 32)
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.Controls.Add(rightLayout, 1, 0);

        var topBar = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 3, RowCount = 1 };
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _lblStats = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Text = "Нажмите «Сгенерировать превью»",
            Font = new Font(Font.FontFamily, 9.5f, FontStyle.Bold),
            ForeColor = Color.FromArgb(245, 200, 95),
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0, 4, 8, 4)
        };
        topBar.Controls.Add(_lblStats, 0, 0);

        _btnLayerSurface = CreateActionButton("Поверхность (Z=0)", () => SwitchPreviewLevel(0));
        _btnLayerSurface.BackColor = Color.FromArgb(48, 128, 215);
        _btnLayerSurface.Margin = new Padding(4, 2, 4, 2);
        topBar.Controls.Add(_btnLayerSurface, 1, 0);

        _btnLayerUnderground = CreateActionButton("Подземелье (Z=1)", () => SwitchPreviewLevel(1));
        _btnLayerUnderground.Enabled = false;
        _btnLayerUnderground.Margin = new Padding(4, 2, 0, 2);
        topBar.Controls.Add(_btnLayerUnderground, 2, 0);

        rightLayout.Controls.Add(topBar, 0, 0);

        _picPreview = new PictureBox
        {
            Dock = DockStyle.Fill,
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(16, 20, 28),
            Margin = new Padding(0, 6, 0, 6)
        };
        rightLayout.Controls.Add(_picPreview, 0, 1);

        _lblLegend = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            Text = "■ Towns   ● Mines (gold)   ◆ Shipyards (cyan)   ◆ Subterranean Gates (green)   ○ Portals (pink/blue)   ◆ Banks (red)   ● Dwellings (orange)",
            Font = new Font(Font.FontFamily, 8.5f),
            ForeColor = Color.FromArgb(175, 185, 200),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(0, 4, 0, 2)
        };
        _i18nControls.Add((_lblLegend,
            "■ Города   ● Шахты (золото)   ◆ Верфи (голубой)   ◆ Входы в подземелье (зелёный)   ○ Порталы (розовый/синий)   ◆ Банки (красный)   ● Двеллинги (оранж.)",
            "■ Towns   ● Mines (gold)   ◆ Shipyards (cyan)   ◆ Subterranean Gates (green)   ○ Portals (pink/blue)   ◆ Banks (red)   ● Dwellings (orange)"));
        rightLayout.Controls.Add(_lblLegend, 0, 2);

        _cmbLanguage.SelectedIndexChanged += (_, _) =>
        {
            ApplyLanguageUi();
            if (!_loadingPrefs) SaveAllPreferences();
        };
        FormClosing += (_, _) =>
        {
            SyncActiveProfileFoldersFromUi();
            SaveAllPreferences();
        };

        PopulateTemplatesForPlayerCount("classic");
        var savedPrefs = RmgUserPreferences.LoadInto(_tuning, ref _balance, _scripts);
        if (savedPrefs != null)
        {
            if (!string.IsNullOrWhiteSpace(savedPrefs.EquiDataDir)) _equiDataDir = savedPrefs.EquiDataDir;
            if (!string.IsNullOrWhiteSpace(savedPrefs.EquiOutDir)) _equiOutDir = savedPrefs.EquiOutDir;
            if (!string.IsNullOrWhiteSpace(savedPrefs.CompDataDir)) _compDataDir = savedPrefs.CompDataDir;
            if (!string.IsNullOrWhiteSpace(savedPrefs.CompOutDir)) _compOutDir = savedPrefs.CompOutDir;
            if (savedPrefs.EnabledBaseBiomeIds != null) _enabledBaseBiomeIds = new HashSet<string>(savedPrefs.EnabledBaseBiomeIds);
            if (savedPrefs.EnabledMicroBiomeIds != null) _enabledMicroBiomeIds = new HashSet<string>(savedPrefs.EnabledMicroBiomeIds);
            if (savedPrefs.AllowedArtifactIds != null) _allowedArtifactIds = new HashSet<int>(savedPrefs.AllowedArtifactIds);
            if (savedPrefs.EnabledBuildings != null) _enabledBuildings = new HashSet<string>(savedPrefs.EnabledBuildings);

            _cmbLanguage.SelectedIndex = Math.Clamp(savedPrefs.Language, 0, _cmbLanguage.Items.Count - 1);
            _cmbProfile.SelectedIndex = Math.Clamp(savedPrefs.GameProfile, 0, _cmbProfile.Items.Count - 1);
        }
        bool startEqui = _cmbProfile.SelectedIndex == 0;
        _txtDataDir.Text = startEqui ? _equiDataDir : _compDataDir;
        _txtOutDir.Text = startEqui ? _equiOutDir : _compOutDir;
        _loadingPrefs = false;

        ApplyLanguageUi();
        _lblStats.Text = SelectedLanguage == H4Language.English
            ? "Ready — configure settings and click 'Generate Preview'."
            : "Готово — выберите параметры и нажмите «Сгенерировать превью».";
    }

    private void SyncActiveProfileFoldersFromUi()
    {
        string d = _txtDataDir.Text.Trim();
        string o = _txtOutDir.Text.Trim();
        if (_cmbProfile.SelectedIndex == 0)
        {
            if (!string.IsNullOrEmpty(d)) _equiDataDir = d;
            if (!string.IsNullOrEmpty(o)) _equiOutDir = o;
        }
        else
        {
            if (!string.IsNullOrEmpty(d)) _compDataDir = d;
            if (!string.IsNullOrEmpty(o)) _compOutDir = o;
        }
    }

    private void SaveAllPreferences()
    {
        if (_loadingPrefs) return;
        SyncActiveProfileFoldersFromUi();
        RmgUserPreferences.SaveFrom(
            _tuning, _balance, _scripts,
            _cmbLanguage.SelectedIndex, _cmbProfile.SelectedIndex,
            _equiDataDir, _equiOutDir, _compDataDir, _compOutDir,
            _enabledBaseBiomeIds, _enabledMicroBiomeIds, _allowedArtifactIds, _enabledBuildings);
    }

    private void OpenFineTuning()
    {
        using var dlg = new FineTuningDialog(_tuning, SelectedLanguage);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            SaveAllPreferences();
            UpdateSummaryLabel();
        }
    }

    private void OpenBiomes()
    {
        using var dlg = new BiomeSelectorDialog(_enabledBaseBiomeIds, _enabledMicroBiomeIds);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _enabledBaseBiomeIds = dlg.EnabledBaseIds;
            _enabledMicroBiomeIds = dlg.EnabledMicroIds;
            SaveAllPreferences();
            UpdateSummaryLabel();
        }
    }

    private void OpenArtifacts()
    {
        try
        {
            var profile = _cmbProfile.SelectedIndex == 0 ? H4GameProfile.Equilibris351 : H4GameProfile.CompleteWoW;
            string dataDir = _txtDataDir.Text.Trim();
            string dbKey = $"{profile}|{dataDir}";
            if (_cachedDb == null || _cachedDbKey != dbKey)
            {
                _cachedDb = H4GameDatabase.Load(dataDir, profile);
                _cachedDbKey = dbKey;
            }
            using var dlg = new ArtifactSelectorDialog(_cachedDb.Artifacts, _allowedArtifactIds);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _allowedArtifactIds = dlg.AllowedArtifactIds;
                SaveAllPreferences();
                UpdateSummaryLabel();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Не удалось загрузить таблицу артефактов:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void OpenBalance()
    {
        using var dlg = new BalanceDialog(_balance, SelectedLanguage);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _balance = dlg.Result;
            SaveAllPreferences();
            UpdateSummaryLabel();
        }
    }

    private void OpenBuildings()
    {
        using var dlg = new BuildingSelectorDialog(_enabledBuildings);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _enabledBuildings = dlg.EnabledBuildings;
            SaveAllPreferences();
            UpdateSummaryLabel();
        }
    }

    private H4Language SelectedLanguage => _cmbLanguage.SelectedIndex == 1 ? H4Language.English : H4Language.Russian;

    private void ApplyLanguageUi()
    {
        bool en = SelectedLanguage == H4Language.English;
        foreach (var (ctrl, ru, enTxt) in _i18nControls)
            ctrl.Text = en ? enTxt : ru;

        int pIdx = _cmbPlayerCount.SelectedIndex;
        _cmbPlayerCount.Items.Clear();
        _cmbPlayerCount.Items.AddRange(en
            ? ["2 Players", "3 Players", "4 Players", "5 Players", "6 Players"]
            : ["2 игрока", "3 игрока", "4 игрока", "5 игроков", "6 игроков"]);
        _cmbPlayerCount.SelectedIndex = Math.Clamp(pIdx, 0, _cmbPlayerCount.Items.Count - 1);

        string? curTplKey = (_cmbTemplate.SelectedItem as TemplateItem)?.Key;
        PopulateTemplatesForPlayerCount(curTplKey);
        UpdateAlliancesButtonText();

        int geoIdx = _cmbGeography.SelectedIndex;
        _cmbGeography.Items.Clear();
        _cmbGeography.Items.AddRange(en
            ? [
                "Continent & Lakes",
                "One Big Island",
                "Separate Islands",
                "Two Continents",
                "Highland Lake",
                "Inland Sea",
                "Archipelago",
                "Ring World",
                "Fractal Pangaea",
                "Fjords"
              ]
            : [
                "Континент и озёра",
                "Один большой остров",
                "Отдельные острова",
                "Два материка",
                "Горное плато",
                "Внутреннее море",
                "Архипелаг",
                "Континент-кольцо",
                "Пангея с бухтами",
                "Фьорды и полуострова"
              ]);
        _cmbGeography.SelectedIndex = Math.Clamp(geoIdx, 0, _cmbGeography.Items.Count - 1);

        Text = en ? $"H4RMG Studio {AppVersion} — Heroes IV Map Generator" : $"H4RMG Studio {AppVersion} — Генератор карт Heroes IV";
        _btnFineTune.Text = en ? "⚙  Fine Tuning..." : "⚙  Тонкая настройка...";
        _btnBiomes.Text = en ? "🌿  Biomes & Mini-Biomes..." : "🌿  Биомы и мини-биомы...";
        _btnArtifacts.Text = en ? "💎  Artifacts..." : "💎  Артефакты...";
        _btnBuildings.Text = en ? "🏛  Buildings, Mines & Dwellings..." : "🏛  Здания, шахты и жилища...";
        _btnBalance.Text = en ? "⚖  Balance Options..." : "⚖  Настройки баланса...";
        _btnScripts.Text = en ? "📜  Scripts & Events..." : "📜  Скрипты и события...";
        _btnGenerate.Text = en ? "Generate Preview" : "Сгенерировать превью";
        _btnSave.Text = en ? "Save .h4c to maps" : "Сохранить .h4c в maps";
        _btnLayerSurface.Text = en ? "Surface" : "Поверхность";
        _btnLayerUnderground.Text = en ? "Underground" : "Подземелье";
        UpdateSummaryLabel();
    }

    private void OpenAlliances()
    {
        using var dlg = new AlliancesDialog(_alliances, SelectedPlayerCount, SelectedLanguage);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            UpdateAlliancesButtonText();
            UpdateSummaryLabel();
        }
    }

    private void UpdateAlliancesButtonText()
    {
        bool en = SelectedLanguage == H4Language.English;
        string summary = _alliances.FormatSummary(SelectedPlayerCount, en);
        _btnAlliances.Text = en ? $"🤝  {summary}  —  Configure..." : $"🤝  {summary}  —  Настроить...";
    }

    private void OpenScripts()
    {
        using var dlg = new ScriptsDialog(_scripts, SelectedLanguage);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            SaveAllPreferences();
            UpdateSummaryLabel();
        }
    }

    private void UpdateSummaryLabel()
    {
        bool en = SelectedLanguage == H4Language.English;
        var tags = new List<string>();
        if (_tuning.HasUnderground) tags.Add(en ? "Underground" : "Подземелье");
        if (_tuning.EnablePortals) tags.Add(en ? "Portals" : "Порталы");
        if (_tuning.RandomizeBiomesAndLayout) tags.Add(en ? "Random Biomes" : "Рандом биомов");
        if (_tuning.BiomeMatchedTowns) tags.Add(en ? "Native Towns" : "Города по биомам");
        if (_tuning.AntiStealGuards) tags.Add(en ? "Anti-Steal" : "Антивор");
        if (_tuning.WanderingArmies) tags.Add(en ? "Wandering Armies" : "Бродячие армии");
        if (_scripts.EnableAiWeeklyResources) tags.Add(en ? "AI Boost" : "Скрипт ИИ");
        tags.Add(en ? $"Mini-Biomes: {_tuning.MicroBiomeCount}" : $"Мини-биомы: {_tuning.MicroBiomeCount}");
        if (_allowedArtifactIds != null) tags.Add(en ? $"Artifacts: {_allowedArtifactIds.Count}" : $"Артефакты: {_allowedArtifactIds.Count}");
        tags.Add(_balance.EnforceBalance ? (en ? "Balance: ON" : "Баланс: ВКЛ") : (en ? "Mode: Adventure" : "Режим: Приключение"));
        _lblSummary.Text = string.Join("  •  ", tags);
    }

    private ComboBox CreateCombo() => new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList,
        BackColor = Color.FromArgb(44, 50, 62),
        ForeColor = Color.White
    };

    private TextBox CreateTextBox(string text) => new()
    {
        Text = text,
        BackColor = Color.FromArgb(44, 50, 62),
        ForeColor = Color.White,
        BorderStyle = BorderStyle.FixedSingle
    };

    private Button CreateActionButton(string text, Action onClick)
    {
        var btn = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(8, 5, 8, 5),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(56, 64, 80),
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = Color.FromArgb(80, 90, 110);
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private TableLayoutPanel WrapWithButton(Control input, string btnText, Action onClick)
    {
        var p = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill, Margin = Padding.Empty };
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        p.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        input.Dock = DockStyle.Fill;
        input.Margin = new Padding(0, 2, 4, 2);
        var btn = CreateActionButton(btnText, onClick);
        btn.Margin = new Padding(2, 0, 0, 0);
        p.Controls.Add(input, 0, 0);
        p.Controls.Add(btn, 1, 0);
        return p;
    }

    private TableLayoutPanel CreateButtonPair(string t1, Action a1, string t2, Action a2)
    {
        var p = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill, Margin = Padding.Empty };
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        var b1 = CreateActionButton(t1, a1); b1.Dock = DockStyle.Fill; b1.Margin = new Padding(0, 0, 3, 0);
        var b2 = CreateActionButton(t2, a2); b2.Dock = DockStyle.Fill; b2.Margin = new Padding(3, 0, 0, 0);
        p.Controls.Add(b1, 0, 0);
        p.Controls.Add(b2, 1, 0);
        return p;
    }

    private void BrowseFolder(TextBox target)
    {
        using var dlg = new FolderBrowserDialog { SelectedPath = target.Text };
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            target.Text = dlg.SelectedPath;
            SyncActiveProfileFoldersFromUi();
            SaveAllPreferences();
        }
    }

    private void OnProfileChanged()
    {
        if (_loadingPrefs) return;
        bool isEqui = _cmbProfile.SelectedIndex == 0;
        _txtDataDir.Text = isEqui ? _equiDataDir : _compDataDir;
        _txtOutDir.Text = isEqui ? _equiOutDir : _compOutDir;
        SaveAllPreferences();
    }

    private int SelectedPlayerCount => Math.Clamp(_cmbPlayerCount.SelectedIndex + 2, 2, 6);

    private RmgTemplate GetSelectedBaseTemplate()
    {
        if (_customLoadedTemplate != null && _cmbTemplate.SelectedItem is TemplateItem ti && ti.Key == "__custom__")
            return _customLoadedTemplate;
        string styleKey = (_cmbTemplate.SelectedItem as TemplateItem)?.Key ?? "classic";
        var geo = (GeographyMode)Math.Clamp(_cmbGeography.SelectedIndex, 0, Enum.GetValues<GeographyMode>().Length - 1);
        return RmgTemplates.CreateDynamicTemplate(SelectedPlayerCount, geo, styleKey, SelectedLanguage == H4Language.English);
    }

    private void PopulateTemplatesForPlayerCount(string? preserveKey = null)
    {
        bool en = SelectedLanguage == H4Language.English;
        (string Key, string Label)[] styles =
        [
            ("classic",      en ? "Classic — equal starts & rich center" : "Классика — равные старты и богатый центр"),
            ("jebus",        en ? "Jebus — rich starts, flanks & dragon center" : "Jebus — мощный старт, фланги и драконий центр"),
            ("scarce",       en ? "Scarce Frontier — lean starts, fight for oases" : "Суровые земли — скромный старт, борьба за оазисы"),
            ("asymmetric",   en ? "Asymmetric — varied realms & strongholds" : "Асимметрия — разные владения и крепости"),
            ("portal-arena", en ? "Portal Arena — enclosed starts, portal links" : "Арена порталов — закрытые старты, проход порталами")
        ];
        _cmbTemplate.BeginUpdate();
        _cmbTemplate.Items.Clear();
        int selectIdx = 0;
        foreach (var (key, label) in styles)
        {
            int idx = _cmbTemplate.Items.Add(new TemplateItem(key, label));
            if (preserveKey != null && key.Equals(preserveKey, StringComparison.OrdinalIgnoreCase))
                selectIdx = idx;
        }
        if (_customLoadedTemplate != null)
        {
            int cIdx = _cmbTemplate.Items.Add(new TemplateItem("__custom__", $"[JSON] {_customLoadedTemplate.Name}"));
            if (preserveKey == "__custom__") selectIdx = cIdx;
        }
        _cmbTemplate.EndUpdate();
        if (_cmbTemplate.Items.Count > 0)
            _cmbTemplate.SelectedIndex = Math.Clamp(selectIdx, 0, _cmbTemplate.Items.Count - 1);
    }

    private void OnTemplateChanged()
    {
        var tpl = GetSelectedBaseTemplate();
        _txtTitle.Text = tpl.Name;
        UpdateSummaryLabel();
    }

    private RmgTemplate BuildEffectiveTemplate()
    {
        var clone = RmgTemplate.FromJson(GetSelectedBaseTemplate().ToJson());
        clone.MapSize = _cmbMapSize.SelectedIndex switch
        {
            0 => H4MapSize.Small,
            1 => H4MapSize.Medium,
            2 => H4MapSize.Large,
            _ => H4MapSize.ExtraLarge
        };
        clone.Geography = (GeographyMode)_cmbGeography.SelectedIndex;
        clone.HasUnderground = _tuning.HasUnderground;
        clone.EnablePortals = _tuning.EnablePortals;
        clone.AntiStealGuards = _tuning.AntiStealGuards;
        if (!string.IsNullOrWhiteSpace(_txtTitle.Text))
            clone.Name = _txtTitle.Text.Trim();
        return clone;
    }

    private void LoadCustomTemplateJson()
    {
        using var dlg = new OpenFileDialog
        {
            Filter = "RMG Template (*.json)|*.json|All files (*.*)|*.*",
            InitialDirectory = Directory.Exists(DefaultTemplatesDir) ? DefaultTemplatesDir : Environment.CurrentDirectory
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            _customLoadedTemplate = RmgTemplate.FromJson(File.ReadAllText(dlg.FileName));
            var customItem = new TemplateItem("__custom__", $"[JSON] {_customLoadedTemplate.Name}");
            int existing = -1;
            for (int i = 0; i < _cmbTemplate.Items.Count; i++)
                if (_cmbTemplate.Items[i] is TemplateItem ti && ti.Key == "__custom__") existing = i;
            if (existing >= 0) _cmbTemplate.Items[existing] = customItem;
            else existing = _cmbTemplate.Items.Add(customItem);
            _cmbTemplate.SelectedIndex = existing;
            OnTemplateChanged();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Ошибка чтения JSON-шаблона:\n{ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveCurrentTemplateJson()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "RMG Template (*.json)|*.json",
            InitialDirectory = Directory.Exists(DefaultTemplatesDir) ? DefaultTemplatesDir : Environment.CurrentDirectory,
            FileName = "custom_template.json"
        };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, BuildEffectiveTemplate().ToJson());
        MessageBox.Show(this, $"Шаблон сохранён:\n{dlg.FileName}", "H4RMG Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void GeneratePreview()
    {
        try
        {
            _btnGenerate.Enabled = false;
            Cursor = Cursors.WaitCursor;
            var sw = Stopwatch.StartNew();

            var profile = _cmbProfile.SelectedIndex == 0 ? H4GameProfile.Equilibris351 : H4GameProfile.CompleteWoW;
            string dataDir = _txtDataDir.Text.Trim();
            string dbKey = $"{profile}|{dataDir}";
            if (_cachedDb == null || _cachedDbKey != dbKey)
            {
                _cachedDb = H4GameDatabase.Load(dataDir, profile);
                _cachedDbKey = dbKey;
            }

            var tpl = BuildEffectiveTemplate();
            int seed = (int)_numSeed.Value;
            string allianceSummary = _alliances.FormatSummary(tpl.PlayerCount, SelectedLanguage == H4Language.English);
            string teamTag = allianceSummary.Contains("FFA", StringComparison.OrdinalIgnoreCase) ? "" : $" [{allianceSummary}]";
            string title = $"{tpl.Name}{teamTag} #{seed}";

            var gen = new H4MapGenerator(_cachedDb);
            _lastResult = gen.Generate(new RmgGenerationOptions(
                Template: tpl,
                Profile: profile,
                Seed: seed,
                CustomTitle: title,
                AntiStealGuards: _tuning.AntiStealGuards,
                TeamMode: TeamMode.FreeForAll,
                TreasureMultiplier: _tuning.TreasurePercent / 100.0,
                GuardMultiplier: _tuning.GuardPercent / 100.0,
                RandomizeBiomesAndLayout: _tuning.RandomizeBiomesAndLayout,
                ForestDensity: _tuning.ForestPercent / 100.0,
                MountainDensity: _tuning.MountainPercent / 100.0,
                DecorDensity: _tuning.DecorPercent / 100.0,
                ArtifactMultiplier: _tuning.ArtifactPercent / 100.0,
                BiomeMatchedTowns: _tuning.BiomeMatchedTowns,
                MicroBiomeCount: _tuning.MicroBiomeCount,
                Balance: _balance,
                EnabledBaseBiomeIds: _enabledBaseBiomeIds,
                EnabledMicroBiomeIds: _enabledMicroBiomeIds,
                AllowedArtifactIds: _allowedArtifactIds,
                EnabledBuildings: _enabledBuildings,
                WanderingArmies: _tuning.WanderingArmies,
                PirateShips: _tuning.PirateShips,
                ExperimentalSchoolSkills: _tuning.ExperimentalSchoolSkills,
                NeutralTownsOverride: _tuning.NeutralTownsOverride,
                EnableAiBoostScripts: _scripts.EnableAiWeeklyResources,
                Language: SelectedLanguage,
                EnableArtifactBuyerShop: _scripts.EnableArtifactBuyerShop,
                EnableRandomEvents: _scripts.EnableRandomEvents,
                ArtifactPricesPath: Path.Combine(DefaultTemplatesDir, "artifact_prices.json"),
                SpawnWeightsPath: Path.Combine(DefaultTemplatesDir, "spawn_weights.json"),
                Starters: _tuning.ToStarterGuarantees(),
                VictoryMode: _scripts.VictoryMode,
                UndergroundStyle: _tuning.UndergroundStyle,
                RandomEvents: _scripts.ToRandomEventOptions(),
                Alliances: _alliances.ToConfig()
            ));

            bool hasUg = _lastResult.Map.Layers.Count >= 2;
            _btnLayerUnderground.Enabled = hasUg;
            SwitchPreviewLevel(0);

            sw.Stop();
            bool en = SelectedLanguage == H4Language.English;
            _lblStats.Text = en
                ? $"Done in {sw.ElapsedMilliseconds} ms | Quality: {_lastResult.QualityScore}/100 ({_lastResult.PassesEvaluated} passes) | {tpl.MapSize}{(hasUg ? "+Underground" : "")} | Objects: {_lastResult.ObjectsPlaced} | Guards: {_lastResult.GuardsPlaced}"
                : $"Готово за {sw.ElapsedMilliseconds} мс | Качество: {_lastResult.QualityScore}/100 ({_lastResult.PassesEvaluated} прох.) | {tpl.MapSize}{(hasUg ? "+Подземелье" : "")} | Объектов: {_lastResult.ObjectsPlaced} | Охран: {_lastResult.GuardsPlaced}";
            _btnSave.Enabled = true;
        }
        catch (Exception ex)
        {
            bool en = SelectedLanguage == H4Language.English;
            MessageBox.Show(this, en ? $"Generation error:\n{ex.Message}" : $"Ошибка генерации:\n{ex.Message}", en ? "Error" : "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
            _btnGenerate.Enabled = true;
        }
    }

    private void SwitchPreviewLevel(int level)
    {
        if (_lastResult == null) return;
        if (level >= _lastResult.Map.Layers.Count) level = 0;
        _btnLayerSurface.BackColor = level == 0 ? Color.FromArgb(48, 128, 215) : Color.FromArgb(56, 64, 80);
        _btnLayerUnderground.BackColor = level == 1 ? Color.FromArgb(46, 152, 82) : Color.FromArgb(56, 64, 80);
        var oldImg = _picPreview.Image;
        _picPreview.Image = MapPreviewRenderer.Render(_lastResult.Map, 720, level);
        oldImg?.Dispose();
    }

    private void SaveCurrentMap()
    {
        if (_lastResult == null) return;
        string outDir = _txtOutDir.Text.Trim();
        Directory.CreateDirectory(outDir);

        string safeName = ToAsciiFileName(_lastResult.Map.Title);
        string fullPath = Path.Combine(outDir, $"{safeName}.h4c");

        try
        {
            H4MapIO.Save(_lastResult.Map, fullPath);
            bool en = SelectedLanguage == H4Language.English;
            MessageBox.Show(this, en ? $"Map saved successfully!\n\n{fullPath}" : $"Карта успешно сохранена!\n\n{fullPath}", "H4RMG Studio", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            bool en = SelectedLanguage == H4Language.English;
            MessageBox.Show(this, en ? $"Failed to save map:\n{ex.Message}" : $"Не удалось сохранить карту:\n{ex.Message}", en ? "Save Error" : "Ошибка сохранения", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /// <summary>
    /// Transliterates Cyrillic to pure ASCII for .h4c filenames so old ANSI HoMM 4 / Campaign Editor
    /// can ALWAYS open and list the file on any Windows locale (while in-game title & texts stay Russian!).
    /// </summary>
    private static string ToAsciiFileName(string raw)
    {
        var sb = new System.Text.StringBuilder(raw.Length + 8);
        foreach (char c in raw)
        {
            string? tr = char.ToLowerInvariant(c) switch
            {
                'а' => "a",  'б' => "b",  'в' => "v",  'г' => "g",  'д' => "d",
                'е' => "e",  'ё' => "e",  'ж' => "zh", 'з' => "z",  'и' => "i",
                'й' => "y",  'к' => "k",  'л' => "l",  'м' => "m",  'н' => "n",
                'о' => "o",  'п' => "p",  'р' => "r",  'с' => "s",  'т' => "t",
                'у' => "u",  'ф' => "f",  'х' => "kh", 'ц' => "ts", 'ч' => "ch",
                'ш' => "sh", 'щ' => "shch",'ъ' => "",  'ы' => "y",  'ь' => "",
                'э' => "e",  'ю' => "yu", 'я' => "ya",
                _ => null
            };
            if (tr != null)
            {
                if (tr.Length > 0 && char.IsUpper(c))
                    sb.Append(char.ToUpperInvariant(tr[0])).Append(tr.AsSpan(1));
                else
                    sb.Append(tr);
            }
            else if (c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_' or '-' or ' ' or '(' or ')' or '#')
            {
                sb.Append(c);
            }
            else
            {
                sb.Append('_');
            }
        }
        string res = sb.ToString().Trim();
        return string.IsNullOrEmpty(res) ? "H4RMG_Map" : res;
    }

    private sealed record TemplateItem(string Key, string Display)
    {
        public override string ToString() => Display;
    }
}
