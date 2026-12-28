using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;

namespace H4RmgGui;

/// <summary>
/// HiDPI dialog to enable/disable any of the 31 Base Biomes and 150 Lore Micro-Biomes,
/// with full descriptions of terrains, flora, decor, and buildings inside each biome.
/// </summary>
public sealed class BiomeSelectorDialog : Form
{
    public HashSet<string> EnabledBaseIds { get; }
    public HashSet<string> EnabledMicroIds { get; }

    public BiomeSelectorDialog(HashSet<string>? initialBase, HashSet<string>? initialMicro, H4Language lang = H4Language.Russian)
    {
        bool en = lang == H4Language.English;
        EnabledBaseIds = initialBase != null
            ? new HashSet<string>(initialBase)
            : H4BiomeRegistry.BaseBiomes.Select(b => b.Id).ToHashSet();
        EnabledMicroIds = initialMicro != null
            ? new HashSet<string>(initialMicro)
            : H4MicroBiomeRegistry.All.Select(m => m.Id).ToHashSet();

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en
            ? $"Biomes Selector ({H4BiomeRegistry.BaseBiomes.Length} Base + {H4MicroBiomeRegistry.All.Length} Mini-Biomes)"
            : $"Выбор биомов ({H4BiomeRegistry.BaseBiomes.Length} базовых + {H4MicroBiomeRegistry.All.Length} мини-биомов)";
        Size = new Size(920, 660);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);

        // Tab 1: Base Biomes
        var tabBase = new TabPage(en ? $"Base Biomes ({H4BiomeRegistry.BaseBiomes.Length})" : $"Базовые биомы ({H4BiomeRegistry.BaseBiomes.Length})")
        {
            BackColor = Color.FromArgb(30, 35, 45),
            ForeColor = Color.White,
            Padding = new Padding(8)
        };
        var lvBase = BuildListView(en ? ["Biome", "Terrains", "Trees, Rocks & Decor"] : ["Биом", "Почвы", "Деревья, скалы и декорации"]);
        foreach (var b in H4BiomeRegistry.BaseBiomes)
        {
            string desc = en
                ? $"Trees: {string.Join(", ", b.TreePools)}; Accents: {string.Join(", ", b.AccentDecorPools)}; Mountains: {string.Join(", ", b.MountainPools)}"
                : $"Деревья: {string.Join(", ", b.TreePools)}; Акценты: {string.Join(", ", b.AccentDecorPools)}; Горы: {string.Join(", ", b.MountainPools)}";
            var item = new ListViewItem([b.Name, $"{b.PrimaryTerrain} + {b.SecondaryTerrain}", desc])
            {
                Tag = b.Id,
                Checked = EnabledBaseIds.Contains(b.Id)
            };
            lvBase.Items.Add(item);
        }
        tabBase.Controls.Add(WrapListWithToolbar(lvBase, EnabledBaseIds, en));
        tabs.TabPages.Add(tabBase);

        // Tab 2: Micro-Biomes
        var tabMicro = new TabPage(en ? $"Mini-Biomes ({H4MicroBiomeRegistry.All.Length})" : $"Мини-биомы ({H4MicroBiomeRegistry.All.Length})")
        {
            BackColor = Color.FromArgb(30, 35, 45),
            ForeColor = Color.White,
            Padding = new Padding(8)
        };
        var lvMicro = BuildListView(en ? ["Mini-Biome", "Category / Style", "Ground, Buildings & Decor"] : ["Мини-биом", "Категория / Стиль", "Почва, постройки и декор"]);
        foreach (var m in H4MicroBiomeRegistry.All)
        {
            string desc = en
                ? $"{m.GroundBrush} | Objects: {string.Join(", ", m.BuildingTags)} | Decor: {m.BorderDecor}, {m.AccentDecor} | Guard ~{m.GuardValue}"
                : $"{m.GroundBrush} | Объекты: {string.Join(", ", m.BuildingTags)} | Декор: {m.BorderDecor}, {m.AccentDecor} | Охрана ~{m.GuardValue}";
            var item = new ListViewItem([m.Name, $"{m.Category} ({m.Style})", desc])
            {
                Tag = m.Id,
                Checked = EnabledMicroIds.Contains(m.Id)
            };
            lvMicro.Items.Add(item);
        }
        tabMicro.Controls.Add(WrapListWithToolbar(lvMicro, EnabledMicroIds, en));
        tabs.TabPages.Add(tabMicro);

        // Bottom OK/Cancel
        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom,
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            Padding = new Padding(10, 8, 10, 10),
            BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = CreateBtn(en ? "Apply" : "Применить", Color.FromArgb(46, 152, 82), () => { });
        btnOk.DialogResult = DialogResult.OK;
        var btnCancel = CreateBtn(en ? "Cancel" : "Отмена", Color.FromArgb(60, 68, 84), () => { });
        btnCancel.DialogResult = DialogResult.Cancel;
        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }

    private ListView BuildListView(string[] cols)
    {
        var lv = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            GridLines = true,
            BackColor = Color.FromArgb(245, 247, 250), // Crisp light surface so WinForms ListView headers & text are 100% readable!
            ForeColor = Color.FromArgb(20, 24, 32)
        };
        lv.Columns.Add(cols[0], 240);
        lv.Columns.Add(cols[1], 200);
        lv.Columns.Add(cols[2], 420);
        lv.SizeChanged += (_, _) =>
        {
            int avail = Math.Max(400, lv.ClientSize.Width - 24);
            lv.Columns[0].Width = (int)(avail * 0.28);
            lv.Columns[1].Width = (int)(avail * 0.22);
            lv.Columns[2].Width = Math.Max(160, avail - lv.Columns[0].Width - lv.Columns[1].Width);
        };
        return lv;
    }

    private Control WrapListWithToolbar(ListView lv, HashSet<string> targetSet, bool en)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 6) };
        string CntFmt() => en ? $"Enabled: {targetSet.Count} / {lv.Items.Count}" : $"Включено: {targetSet.Count} / {lv.Items.Count}";
        var lblCount = new Label { Text = CntFmt(), AutoSize = true, Margin = new Padding(8, 6, 8, 4), ForeColor = Color.Gold };

        lv.ItemChecked += (_, e) =>
        {
            if (e.Item.Tag is string id)
            {
                if (e.Item.Checked) targetSet.Add(id);
                else targetSet.Remove(id);
                lblCount.Text = CntFmt();
            }
        };

        bar.Controls.Add(CreateBtn(en ? "Select All" : "Выбрать все", Color.FromArgb(56, 64, 80), () =>
        {
            lv.BeginUpdate();
            foreach (ListViewItem it in lv.Items) it.Checked = true;
            lv.EndUpdate();
        }));
        bar.Controls.Add(CreateBtn(en ? "Clear All" : "Снять все", Color.FromArgb(56, 64, 80), () =>
        {
            lv.BeginUpdate();
            foreach (ListViewItem it in lv.Items) it.Checked = false;
            lv.EndUpdate();
        }));
        bar.Controls.Add(lblCount);

        panel.Controls.Add(bar, 0, 0);
        panel.Controls.Add(lv, 0, 1);
        return panel;
    }

    private Button CreateBtn(string text, Color bg, Action click)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(10, 5, 10, 5),
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = Color.White,
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += (_, _) => click();
        return b;
    }
}

/// <summary>
/// HiDPI Artifact Whitelist / Blacklist dialog loaded directly from table.artifacts.h4d.
/// Supports enabling ALL artifacts (including campaign & expansion artifacts!) or blacklisting specific ones.
/// </summary>
public sealed class ArtifactSelectorDialog : Form
{
    public HashSet<int>? AllowedArtifactIds { get; private set; } // null = game default

    public ArtifactSelectorDialog(IReadOnlyList<H4ArtifactDef> artifacts, HashSet<int>? currentAllowed, H4Language lang = H4Language.Russian)
    {
        bool en = lang == H4Language.English;
        int maxCount = Math.Min(248, artifacts.Count);
        var working = currentAllowed != null
            ? new HashSet<int>(currentAllowed)
            : Enumerable.Range(0, maxCount).ToHashSet();
        bool useCustom = currentAllowed != null;

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en
            ? $"Artifacts ({maxCount} from game database — Whitelist / Blacklist)"
            : $"Артефакты ({maxCount} шт. из базы игры — белый/чёрный список)";
        Size = new Size(860, 650);
        MinimumSize = new Size(700, 500);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10) };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 6) };
        var chkCustom = new CheckBox
        {
            Text = en
                ? "Use custom artifact whitelist (unbans campaign & expansion artifacts)"
                : "Использовать свой список артефактов (разблокирует сюжетные и из дополнений)",
            AutoSize = true,
            Checked = useCustom,
            ForeColor = Color.Gold,
            Margin = new Padding(4, 6, 12, 4)
        };
        var txtSearch = new TextBox
        {
            Width = 190,
            PlaceholderText = en ? "Search artifact..." : "Поиск артефакта...",
            BackColor = Color.FromArgb(44, 50, 62),
            ForeColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(4, 4, 8, 4)
        };
        var lblCount = new Label { AutoSize = true, ForeColor = Color.LightSkyBlue, Margin = new Padding(6, 6, 6, 4) };

        var lv = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            GridLines = true,
            BackColor = Color.FromArgb(245, 247, 250),
            ForeColor = Color.FromArgb(20, 24, 32)
        };
        lv.Columns.Add("ID", 55);
        lv.Columns.Add(en ? "Artifact Name" : "Название артефакта", 280);
        lv.Columns.Add(en ? "Class / Tier" : "Класс / Тир", 140);
        lv.Columns.Add(en ? "Slot" : "Слот", 130);
        lv.Columns.Add(en ? "Cost (Gold)" : "Цена (золото)", 110);
        lv.SizeChanged += (_, _) =>
        {
            int avail = Math.Max(420, lv.ClientSize.Width - 24);
            lv.Columns[0].Width = (int)(avail * 0.08);
            lv.Columns[1].Width = (int)(avail * 0.42);
            lv.Columns[2].Width = (int)(avail * 0.18);
            lv.Columns[3].Width = (int)(avail * 0.18);
            lv.Columns[4].Width = Math.Max(80, avail - lv.Columns[0].Width - lv.Columns[1].Width - lv.Columns[2].Width - lv.Columns[3].Width);
        };

        bool suppress = false;
        void RefreshList(string filter)
        {
            suppress = true;
            lv.BeginUpdate();
            lv.Items.Clear();
            for (int id = 0; id < maxCount; id++)
            {
                var a = artifacts[id];
                if (!string.IsNullOrWhiteSpace(filter) &&
                    !a.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                    !a.Tier.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    continue;
                var it = new ListViewItem([id.ToString(), a.Name, a.Tier, a.Slot, a.Cost.ToString()])
                {
                    Tag = id,
                    Checked = working.Contains(id)
                };
                lv.Items.Add(it);
            }
            lv.EndUpdate();
            suppress = false;
            lblCount.Text = en ? $"Allowed: {working.Count} / {maxCount}" : $"Разрешено: {working.Count} / {maxCount}";
        }

        lv.ItemChecked += (_, e) =>
        {
            if (suppress || e.Item.Tag is not int id) return;
            if (e.Item.Checked) working.Add(id);
            else working.Remove(id);
            chkCustom.Checked = true;
            lblCount.Text = en ? $"Allowed: {working.Count} / {maxCount}" : $"Разрешено: {working.Count} / {maxCount}";
        };

        txtSearch.TextChanged += (_, _) => RefreshList(txtSearch.Text.Trim());

        Button MakeBtn(string text, Color bg, Action act)
        {
            var b = new Button { Text = text, AutoSize = true, Padding = new Padding(8, 4, 8, 4), FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => act();
            return b;
        }

        topBar.Controls.Add(chkCustom);
        topBar.Controls.Add(txtSearch);
        topBar.Controls.Add(MakeBtn(en ? "Enable ALL (incl. campaign)" : "Включить ВСЕ (вкл. сюжетные)", Color.FromArgb(48, 128, 215), () =>
        {
            chkCustom.Checked = true;
            working = Enumerable.Range(0, maxCount).ToHashSet();
            RefreshList(txtSearch.Text.Trim());
        }));
        topBar.Controls.Add(MakeBtn(en ? "Clear All" : "Снять все", Color.FromArgb(65, 72, 88), () =>
        {
            chkCustom.Checked = true;
            working.Clear();
            RefreshList(txtSearch.Text.Trim());
        }));
        topBar.Controls.Add(lblCount);

        layout.Controls.Add(topBar, 0, 0);
        layout.Controls.Add(lv, 0, 1);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var btnOk = MakeBtn(en ? "Apply" : "Применить", Color.FromArgb(46, 152, 82), () =>
        {
            AllowedArtifactIds = chkCustom.Checked ? working : null;
        });
        btnOk.DialogResult = DialogResult.OK;
        var btnCancel = MakeBtn(en ? "Cancel" : "Отмена", Color.FromArgb(60, 68, 84), () => { });
        btnCancel.DialogResult = DialogResult.Cancel;
        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        layout.Controls.Add(bottom, 0, 2);

        AcceptButton = btnOk;
        CancelButton = btnCancel;
        RefreshList("");
    }
}

/// <summary>
/// HiDPI 4-tab dialog to enable/disable ALL map buildings:
/// 1) Power-ups & Utility (30), 2) Creature Banks (17), 3) Mines, Schools & Landmarks (24), 4) Creature Dwellings (51).
/// </summary>
public sealed class BuildingSelectorDialog : Form
{
    public HashSet<string> EnabledBuildings { get; }

    public static readonly (string Key, string CategoryRu, string CategoryEn, string DescRu, string DescEn)[] SpecialLandmarks =
    [
        ("Gold Mine",           "Шахта",     "Mine",     "Золотая шахта (+1000 золота/день)",                                    "Gold Mine (+1,000 Gold/day)"),
        ("Sawmill",             "Шахта",     "Mine",     "Лесопилка (+2 дерева/день)",                                           "Sawmill (+2 Wood/day)"),
        ("Ore Pit",             "Шахта",     "Mine",     "Рудная шахта (+2 руды/день)",                                          "Ore Pit (+2 Ore/day)"),
        ("Crystal Mine",        "Шахта",     "Mine",     "Кристальная шахта (+1 кристалл/день)",                                 "Crystal Mine (+1 Crystal/day)"),
        ("Sulfur Mine",         "Шахта",     "Mine",     "Серная шахта (+1 сера/день)",                                          "Sulfur Mine (+1 Sulfur/day)"),
        ("Alchemist Lab",       "Шахта",     "Mine",     "Лаборатория алхимика (+1 ртуть/день)",                                 "Alchemist's Lab (+1 Mercury/day)"),
        ("Gem Mine",            "Шахта",     "Mine",     "Шахта самоцветов (+1 самоцвет/день)",                                  "Gem Mine (+1 Gem/day)"),
        ("Water Wheel",         "Недельный", "Weekly",   "Водяная мельница на реке (еженедельное золото)",                       "Riverside Water Wheel (weekly Gold)"),
        ("Weekly Generators",   "Недельный", "Weekly",   "Кристальный сад, Яма бесов, Сад лепреконов, Хижина дровосека, Гильдия шахтёров", "Crystal Garden, Imp Pit, Leprechaun, Woodcutter's Cottage, Miner's Guild"),
        ("Skill Schools",       "Обучение",  "Training", "Университет магии, Военный колледж, Библиотека, Гильдия ветеранов, Хижина ведьмы", "Magic University, War College, Library, Veteran's Guild, Witch's Hut"),
        ("Outdoor Mage Guilds", "Магия",     "Magic",    "Уличные Гильдии Магов (Жизнь/Порядок/Смерть/Хаос/Природа)",            "Outdoor Mage Guilds (Life/Order/Death/Chaos/Nature conservatories)"),
        ("Prisons",             "Герои",     "Heroes",   "Тюрьмы с пленными героями (уровень скалируется от расстояния до города)", "Prisons with captive heroes (level scales with distance from town)"),
        ("Obelisks",            "Разведка",  "Scouting", "Обелиски (золотые и чёрные)",                                          "Obelisks (Gold & Black)"),
        ("Magi Hut & Eye",      "Разведка",  "Scouting", "Парные Хижины и Глаза Мага на богатые мини-биомы/обелиски/реликвии",   "Paired Hut & Eye of the Magi revealing mini-biomes, obelisks & relics"),
        ("Lighthouses",         "Море",      "Sea",      "Маяки на побережье (+ход на море)",                                    "Coastal Lighthouses (+sea movement)")
    ];

    public static HashSet<string> CreateAllEnabledSet()
    {
        var set = new HashSet<string>();
        foreach (var b in H4ObjectCatalog.PowerUpBuildings) set.Add(b.Name);
        foreach (var b in H4ObjectCatalog.CreatureBanks) set.Add(b.Name);
        foreach (var s in SpecialLandmarks) set.Add(s.Key);
        foreach (var d in H4ObjectCatalog.SpecificDwellings) set.Add(d.DefName);
        return set;
    }

    public BuildingSelectorDialog(HashSet<string>? initial, H4Language lang = H4Language.Russian)
    {
        bool en = lang == H4Language.English;
        EnabledBuildings = initial != null
            ? new HashSet<string>(initial)
            : CreateAllEnabledSet();

        int totalAll = H4ObjectCatalog.PowerUpBuildings.Length + H4ObjectCatalog.CreatureBanks.Length
            + SpecialLandmarks.Length + H4ObjectCatalog.SpecificDwellings.Length;

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = en
            ? $"Buildings, Mines, Banks & Dwellings ({totalAll} objects)"
            : $"Выбор зданий, шахт, банков и жилищ ({totalAll} объектов)";
        Size = new Size(880, 620);
        MinimumSize = new Size(700, 480);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);

        TabPage BuildTab(string title, string col0, string col1, string col2, IEnumerable<(string Tag, string C0, string C1, string C2)> rows)
        {
            var page = new TabPage(title) { BackColor = Color.FromArgb(30, 35, 45), ForeColor = Color.White, Padding = new Padding(8) };
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            page.Controls.Add(layout);

            var lv = new ListView
            {
                Dock = DockStyle.Fill, View = View.Details, CheckBoxes = true, FullRowSelect = true, GridLines = true,
                BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.FromArgb(20, 24, 32)
            };
            lv.Columns.Add(col0, 230);
            lv.Columns.Add(col1, 120);
            lv.Columns.Add(col2, 420);
            lv.SizeChanged += (_, _) =>
            {
                int avail = Math.Max(360, lv.ClientSize.Width - 24);
                lv.Columns[0].Width = (int)(avail * 0.30);
                lv.Columns[1].Width = (int)(avail * 0.16);
                lv.Columns[2].Width = Math.Max(180, avail - lv.Columns[0].Width - lv.Columns[1].Width);
            };

            bool suppress = true;
            foreach (var r in rows)
            {
                lv.Items.Add(new ListViewItem([r.C0, r.C1, r.C2])
                {
                    Tag = r.Tag,
                    Checked = EnabledBuildings.Contains(r.Tag)
                });
            }
            suppress = false;

            var lblCount = new Label { AutoSize = true, ForeColor = Color.FromArgb(245, 200, 95), Margin = new Padding(10, 6, 4, 4) };
            void UpdateTabCount()
            {
                int on = lv.Items.Cast<ListViewItem>().Count(i => i.Checked);
                lblCount.Text = en ? $"Enabled: {on} / {lv.Items.Count}" : $"Включено: {on} / {lv.Items.Count}";
            }
            UpdateTabCount();

            lv.ItemChecked += (_, e) =>
            {
                if (suppress || e.Item.Tag is not string tag) return;
                if (e.Item.Checked) EnabledBuildings.Add(tag);
                else EnabledBuildings.Remove(tag);
                UpdateTabCount();
            };

            Button MakeBtn(string text, Color bg, Action act)
            {
                var b = new Button { Text = text, AutoSize = true, Padding = new Padding(8, 4, 8, 4), FlatStyle = FlatStyle.Flat, BackColor = bg, ForeColor = Color.White, Cursor = Cursors.Hand };
                b.FlatAppearance.BorderSize = 0;
                b.Click += (_, _) => act();
                return b;
            }

            var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            topBar.Controls.Add(MakeBtn(en ? "Select All" : "Выбрать все", Color.FromArgb(48, 128, 215), () =>
            {
                suppress = true;
                foreach (ListViewItem it in lv.Items) { it.Checked = true; EnabledBuildings.Add((string)it.Tag!); }
                suppress = false;
                UpdateTabCount();
            }));
            topBar.Controls.Add(MakeBtn(en ? "Clear All" : "Снять все", Color.FromArgb(65, 72, 88), () =>
            {
                suppress = true;
                foreach (ListViewItem it in lv.Items) { it.Checked = false; EnabledBuildings.Remove((string)it.Tag!); }
                suppress = false;
                UpdateTabCount();
            }));
            topBar.Controls.Add(lblCount);

            layout.Controls.Add(topBar, 0, 0);
            layout.Controls.Add(lv, 0, 1);
            return page;
        }

        tabs.TabPages.Add(BuildTab(
            en ? $"Power-Ups ({H4ObjectCatalog.PowerUpBuildings.Length})" : $"Усиления ({H4ObjectCatalog.PowerUpBuildings.Length})",
            en ? "Building" : "Здание", en ? "Value" : "Ценность", en ? "Effect / Description" : "Эффект / Описание",
            H4ObjectCatalog.PowerUpBuildings.Select(b => (b.Name, b.Name, b.Value.ToString(), en ? $"{b.TypeName} ({b.SubTypeName})" : H4ObjectCatalog.GetBuildingDescription(b.Name)))));

        tabs.TabPages.Add(BuildTab(
            en ? $"Creature Banks ({H4ObjectCatalog.CreatureBanks.Length})" : $"Банки существ ({H4ObjectCatalog.CreatureBanks.Length})",
            en ? "Creature Bank" : "Банк существ", en ? "Value" : "Ценность", en ? "Description" : "Описание",
            H4ObjectCatalog.CreatureBanks.Select(b => (b.Name, b.Name, b.Value.ToString(), en ? $"Creature Bank ({b.SubTypeName})" : $"Банк существ ({b.SubTypeName})"))));

        tabs.TabPages.Add(BuildTab(
            en ? $"Mines & Landmarks ({SpecialLandmarks.Length})" : $"Шахты и объекты ({SpecialLandmarks.Length})",
            en ? "Object" : "Объект", en ? "Type" : "Тип", en ? "Description" : "Описание",
            SpecialLandmarks.Select(s => (s.Key, s.Key, en ? s.CategoryEn : s.CategoryRu, en ? s.DescEn : s.DescRu))));

        tabs.TabPages.Add(BuildTab(
            en ? $"Dwellings ({H4ObjectCatalog.SpecificDwellings.Length})" : $"Жилища / Dwellings ({H4ObjectCatalog.SpecificDwellings.Length})",
            en ? "Dwelling" : "Жилище", en ? "Tier / Biome" : "Ранг / Биом", en ? "Creature" : "Существо",
            H4ObjectCatalog.SpecificDwellings.Select(d => (d.DefName, d.DefName.Replace("creature generators.", ""), en ? $"Tier {d.Level} ({d.Theme})" : $"Ур.{d.Level} ({d.Theme})", d.SubTypeName.Replace("_dwelling", "")))));

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true,
            Padding = new Padding(10, 8, 10, 10), BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = new Button { Text = en ? "Apply" : "Применить", AutoSize = true, Padding = new Padding(14, 6, 14, 6), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 152, 82), ForeColor = Color.White, DialogResult = DialogResult.OK };
        btnOk.FlatAppearance.BorderSize = 0;
        var btnCancel = new Button { Text = en ? "Cancel" : "Отмена", AutoSize = true, Padding = new Padding(12, 6, 12, 6), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 68, 84), ForeColor = Color.White, DialogResult = DialogResult.Cancel };
        btnCancel.FlatAppearance.BorderSize = 0;
        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
