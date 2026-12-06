using H4Core.Data;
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

    public BiomeSelectorDialog(HashSet<string>? initialBase, HashSet<string>? initialMicro)
    {
        EnabledBaseIds = initialBase != null
            ? new HashSet<string>(initialBase)
            : H4BiomeRegistry.BaseBiomes.Select(b => b.Id).ToHashSet();
        EnabledMicroIds = initialMicro != null
            ? new HashSet<string>(initialMicro)
            : H4MicroBiomeRegistry.All.Select(m => m.Id).ToHashSet();

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = $"Выбор биомов ({H4BiomeRegistry.BaseBiomes.Length} базовых + {H4MicroBiomeRegistry.All.Length} мини-биомов)";
        Size = new Size(920, 660);
        MinimumSize = new Size(760, 520);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var tabs = new TabControl { Dock = DockStyle.Fill };
        Controls.Add(tabs);

        // Tab 1: 31 Base Biomes
        var tabBase = new TabPage($"Базовые биомы ({H4BiomeRegistry.BaseBiomes.Length})")
        {
            BackColor = Color.FromArgb(30, 35, 45),
            ForeColor = Color.White,
            Padding = new Padding(8)
        };
        var lvBase = BuildListView(["Биом", "Почвы", "Деревья, скалы и декорации"]);
        foreach (var b in H4BiomeRegistry.BaseBiomes)
        {
            string desc = $"Деревья: {string.Join(", ", b.TreePools)}; Акценты: {string.Join(", ", b.AccentDecorPools)}; Горы: {string.Join(", ", b.MountainPools)}";
            var item = new ListViewItem([b.Name, $"{b.PrimaryTerrain} + {b.SecondaryTerrain}", desc])
            {
                Tag = b.Id,
                Checked = EnabledBaseIds.Contains(b.Id)
            };
            lvBase.Items.Add(item);
        }
        tabBase.Controls.Add(WrapListWithToolbar(lvBase, EnabledBaseIds));
        tabs.TabPages.Add(tabBase);

        // Tab 2: 150 Micro-Biomes
        var tabMicro = new TabPage($"Мини-биомы ({H4MicroBiomeRegistry.All.Length})")
        {
            BackColor = Color.FromArgb(30, 35, 45),
            ForeColor = Color.White,
            Padding = new Padding(8)
        };
        var lvMicro = BuildListView(["Мини-биом", "Категория / Стиль", "Почва, постройки и декор"]);
        foreach (var m in H4MicroBiomeRegistry.All)
        {
            string desc = $"{m.GroundBrush} | Объекты: {string.Join(", ", m.BuildingTags)} | Декор: {m.BorderDecor}, {m.AccentDecor} | Охрана ~{m.GuardValue}";
            var item = new ListViewItem([m.Name, $"{m.Category} ({m.Style})", desc])
            {
                Tag = m.Id,
                Checked = EnabledMicroIds.Contains(m.Id)
            };
            lvMicro.Items.Add(item);
        }
        tabMicro.Controls.Add(WrapListWithToolbar(lvMicro, EnabledMicroIds));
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

        var btnOk = CreateBtn("Применить", Color.FromArgb(46, 152, 82), () => { });
        btnOk.DialogResult = DialogResult.OK;
        var btnCancel = CreateBtn("Отмена", Color.FromArgb(60, 68, 84), () => { });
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

    private Control WrapListWithToolbar(ListView lv, HashSet<string> targetSet)
    {
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 6) };
        var lblCount = new Label { Text = $"Включено: {targetSet.Count} / {lv.Items.Count}", AutoSize = true, Margin = new Padding(8, 6, 8, 4), ForeColor = Color.Gold };

        lv.ItemChecked += (_, e) =>
        {
            if (e.Item.Tag is string id)
            {
                if (e.Item.Checked) targetSet.Add(id);
                else targetSet.Remove(id);
                lblCount.Text = $"Включено: {targetSet.Count} / {lv.Items.Count}";
            }
        };

        bar.Controls.Add(CreateBtn("Выбрать все", Color.FromArgb(56, 64, 80), () =>
        {
            lv.BeginUpdate();
            foreach (ListViewItem it in lv.Items) it.Checked = true;
            lv.EndUpdate();
        }));
        bar.Controls.Add(CreateBtn("Снять все", Color.FromArgb(56, 64, 80), () =>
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

    public ArtifactSelectorDialog(IReadOnlyList<H4ArtifactDef> artifacts, HashSet<int>? currentAllowed)
    {
        int maxCount = Math.Min(248, artifacts.Count);
        var working = currentAllowed != null
            ? new HashSet<int>(currentAllowed)
            : Enumerable.Range(0, maxCount).ToHashSet();
        bool useCustom = currentAllowed != null;

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = $"Артефакты ({maxCount} шт. из базы игры — белый/чёрный список)";
        Size = new Size(860, 650);
        MinimumSize = new Size(700, 500);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(10) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(layout);

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Padding = new Padding(0, 0, 0, 6) };
        var chkCustom = new CheckBox
        {
            Text = "Use custom artifact whitelist (unbans campaign & expansion artifacts)",
            AutoSize = true,
            Checked = useCustom,
            ForeColor = Color.Gold,
            Margin = new Padding(4, 6, 12, 4)
        };
        var txtSearch = new TextBox
        {
            Width = 190,
            PlaceholderText = "Search artifact...",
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
        lv.Columns.Add("Название артефакта", 280);
        lv.Columns.Add("Класс / Тир", 140);
        lv.Columns.Add("Слот", 130);
        lv.Columns.Add("Цена (золото)", 110);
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
            lblCount.Text = $"Разрешено: {working.Count} / {maxCount}";
        }

        lv.ItemChecked += (_, e) =>
        {
            if (suppress || e.Item.Tag is not int id) return;
            if (e.Item.Checked) working.Add(id);
            else working.Remove(id);
            chkCustom.Checked = true;
            lblCount.Text = $"Разрешено: {working.Count} / {maxCount}";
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
        topBar.Controls.Add(MakeBtn("Включить ВСЕ (вкл. сюжетные)", Color.FromArgb(48, 128, 215), () =>
        {
            chkCustom.Checked = true;
            working = Enumerable.Range(0, maxCount).ToHashSet();
            RefreshList(txtSearch.Text.Trim());
        }));
        topBar.Controls.Add(MakeBtn("Снять все", Color.FromArgb(65, 72, 88), () =>
        {
            chkCustom.Checked = true;
            working.Clear();
            RefreshList(txtSearch.Text.Trim());
        }));
        topBar.Controls.Add(lblCount);

        layout.Controls.Add(topBar, 0, 0);
        layout.Controls.Add(lv, 0, 1);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var btnOk = MakeBtn("Применить", Color.FromArgb(46, 152, 82), () =>
        {
            AllowedArtifactIds = chkCustom.Checked ? working : null;
        });
        btnOk.DialogResult = DialogResult.OK;
        var btnCancel = MakeBtn("Отмена", Color.FromArgb(60, 68, 84), () => { });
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

    public static readonly (string Key, string Category, string Desc)[] SpecialLandmarks =
    [
        ("Gold Mine",           "Шахта",      "Золотая шахта (+1000 золота/день)"),
        ("Sawmill",             "Шахта",      "Лесопилка (+2 дерева/день)"),
        ("Ore Pit",             "Шахта",      "Рудная шахта (+2 руды/день)"),
        ("Crystal Mine",        "Шахта",      "Кристальная шахта (+1 кристалл/день)"),
        ("Sulfur Mine",         "Шахта",      "Серная шахта (+1 сера/день)"),
        ("Alchemist Lab",       "Шахта",      "Лаборатория алхимика (+1 ртуть/день)"),
        ("Gem Mine",            "Шахта",      "Шахта самоцветов (+1 самоцвет/день)"),
        ("Water Wheel",         "Недельный",  "Водяная мельница на реке (еженедельное золото)"),
        ("Weekly Generators",   "Недельный",  "Кристальный сад, Яма бесов, Сад лепреконов, Хижина дровосека, Гильдия шахтёров"),
        ("Skill Schools",       "Обучение",   "Университет магии, Военный колледж, Библиотека, Гильдия ветеранов, Хижина ведьмы"),
        ("Outdoor Mage Guilds", "Магия",      "Уличные Гильдии Магов (Жизнь/Порядок/Смерть/Хаос/Природа, из дополнений)"),
        ("Prisons",             "Герои",      "Тюрьмы с пленными героями (уровень скалируется от расстояния до города)"),
        ("Obelisks",            "Разведка",   "Обелиски (золотые и чёрные)"),
        ("Magi Hut & Eye",      "Разведка",   "Парные Хижины и Глаза Мага на богатые мини-биомы/обелиски/реликвии"),
        ("Lighthouses",         "Море",       "Маяки на побережье (+ход на море)")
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

    public BuildingSelectorDialog(HashSet<string>? initial)
    {
        EnabledBuildings = initial != null
            ? new HashSet<string>(initial)
            : CreateAllEnabledSet();

        int totalAll = H4ObjectCatalog.PowerUpBuildings.Length + H4ObjectCatalog.CreatureBanks.Length
            + SpecialLandmarks.Length + H4ObjectCatalog.SpecificDwellings.Length;

        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = $"Выбор зданий, шахт, банков и жилищ ({totalAll} объектов)";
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
                lblCount.Text = $"Включено: {on} / {lv.Items.Count}";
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
            topBar.Controls.Add(MakeBtn("Выбрать все", Color.FromArgb(48, 128, 215), () =>
            {
                suppress = true;
                foreach (ListViewItem it in lv.Items) { it.Checked = true; EnabledBuildings.Add((string)it.Tag!); }
                suppress = false;
                UpdateTabCount();
            }));
            topBar.Controls.Add(MakeBtn("Снять все", Color.FromArgb(65, 72, 88), () =>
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

        tabs.TabPages.Add(BuildTab($"Усиления ({H4ObjectCatalog.PowerUpBuildings.Length})", "Здание", "Ценность", "Эффект / Описание",
            H4ObjectCatalog.PowerUpBuildings.Select(b => (b.Name, b.Name, b.Value.ToString(), H4ObjectCatalog.GetBuildingDescription(b.Name)))));

        tabs.TabPages.Add(BuildTab($"Банки существ ({H4ObjectCatalog.CreatureBanks.Length})", "Банк существ", "Ценность", "Описание",
            H4ObjectCatalog.CreatureBanks.Select(b => (b.Name, b.Name, b.Value.ToString(), $"Банк существ ({b.SubTypeName})"))));

        tabs.TabPages.Add(BuildTab($"Шахты и объекты ({SpecialLandmarks.Length})", "Объект", "Тип", "Описание",
            SpecialLandmarks.Select(s => (s.Key, s.Key, s.Category, s.Desc))));

        tabs.TabPages.Add(BuildTab($"Жилища / Dwellings ({H4ObjectCatalog.SpecificDwellings.Length})", "Жилище", "Ранг / Биом", "Существо",
            H4ObjectCatalog.SpecificDwellings.Select(d => (d.DefName, d.DefName.Replace("creature generators.", ""), $"Ур.{d.Level} ({d.Theme})", d.SubTypeName.Replace("_dwelling", "")))));

        var bottom = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, FlowDirection = FlowDirection.RightToLeft, AutoSize = true,
            Padding = new Padding(10, 8, 10, 10), BackColor = Color.FromArgb(24, 28, 36)
        };
        Controls.Add(bottom);

        var btnOk = new Button { Text = "Apply", AutoSize = true, Padding = new Padding(14, 6, 14, 6), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 152, 82), ForeColor = Color.White, DialogResult = DialogResult.OK };
        btnOk.FlatAppearance.BorderSize = 0;
        var btnCancel = new Button { Text = "Cancel", AutoSize = true, Padding = new Padding(12, 6, 12, 6), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(60, 68, 84), ForeColor = Color.White, DialogResult = DialogResult.Cancel };
        btnCancel.FlatAppearance.BorderSize = 0;
        bottom.Controls.Add(btnOk);
        bottom.Controls.Add(btnCancel);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}
