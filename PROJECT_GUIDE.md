# H4RMG Studio — Архитектура проекта и руководство по разработке

Современный генератор случайных карт (RMG) для **Heroes of Might and Magic IV**, поддерживающий обе версии игры:
- **HoMM 4 Complete (Winds of War)** — `D:\games\HoMM 4 Complete`
- **Equilibris 3.51** — `D:\games\HoMM 4+equilibris`

Написан на **C# (.NET 10)** без внешних NuGet-зависимостей (собирается офлайн за ~4–6 секунд).

---

## 1. Структура репозитория (`d:\Downloads\h4project`)

```text
d:\Downloads\h4project\
├── H4Project.sln                     # Главное решение .NET 10
├── PROJECT_GUIDE.md                  # Этот документ
├── src\
│   ├── H4Core\                       # Библиотека форматов HoMM 4 (.h4r, .h4d, .h4c)
│   │   ├── Archives\H4RArchive.cs    # Чтение архивов heroes4.h4r / equi.h4r / text.h4r
│   │   ├── Tables\H4Table.cs         # Парсер бинарных таблиц table.*.h4d
│   │   ├── Data\H4GameDatabase.cs    # База 73 существ + 257 артефактов (WoW и Equilibris)
│   │   └── Maps\
│   │       ├── H4Enums.cs            # Размеры карт, цвета игроков, биомы, дороги, CaveStone
│   │       ├── H4Tile.cs             # Клетки, оверлеи ландшафта/дорог, слой высот
│   │       ├── H4GridGeometry.cs     # Ромбовидная сетка HoMM 4 (76/152/228/304)
│   │       ├── H4Objects.cs          # Классы всех объектов карты (города, шахты, порталы, врата и т.д.)
│   │       └── H4MapIO.cs            # Бинарный сериализатор/десериализатор .h4c (WoW/Equi v29)
│   ├── H4Rmg\                        # Движок генерации случайных карт
│   │   ├── Catalog\H4ObjectCatalog.cs# Каталог объектов, декораций, расчёт силы охраны
│   │   ├── Templates\RmgTemplate.cs  # Модели шаблонов, GeographyMode, TeamMode, 8 пресетов
│   │   └── Engine\
│   │       ├── H4OverlayTables.cs    # Таблицы масок переходов (обучены на 87 официальных картах)
│   │       ├── H4AutoTiler.cs        # Автотайлинг биомов/рек/дорог, рельеф, озёра, плато
│   │       ├── H4RoadRouter.cs       # A*-маршрутизатор дорог с обходом зданий и переиспользованием трасс
│   │       └── H4MapGenerator.cs     # Главный пайплайн генерации (поверхность + подземелье + порталы)
│   ├── H4Cli\Program.cs              # Консольная утилита (генерация, экспорт шаблонов, инспекция .h4r/.h4c)
│   └── H4RmgGui\                     # Windows Desktop GUI (WinForms, HiDPI PerMonitorV2)
│       ├── MainForm.cs               # Главная форма с крутилками, 2v2 Co-op, загрузкой JSON
│       └── MapPreviewRenderer.cs     # 2D-превью карты (развёрнутое на 45° в квадрат, слои Z=0 и Z=1)
├── templates\                        # Экспортированные редактируемые JSON-шаблоны (8 штук)
├── out\                              # Сгенерированные тестовые .h4c и ручные референсы
├── samples\                          # 3 эталонные карты Equilibris (100% byte-for-byte round-trip)
└── docs\                             # Спецификация формата .h4c (h4c_spec_ref.txt + картинки)
```

---

## 2. Сборка и запуск

### Запуск GUI
После сборки запускать напрямую:
`d:\Downloads\h4project\src\H4RmgGui\bin\Release\net10.0-windows\H4RmgGui.exe`

### Сборка из терминала
```powershell
dotnet build d:\Downloads\h4project\H4Project.sln -c Release
```

### Основные команды CLI (`H4Cli.exe`)
```powershell
# Экспорт всех 8 встроенных шаблонов в редактируемые JSON:
H4Cli.exe export-templates d:\Downloads\h4project\templates

# Генерация карты (equi | complete) (имя_шаблона | путь_к.json) (seed) (выходной.h4c) [флаги]
H4Cli.exe generate equi 4p 2026 out\coop.h4c --coop2v2 --underground
H4Cli.exe generate equi templates\four-islands.json 4004 out\islands.h4c --anti-steal
H4Cli.exe generate complete portal-arena 5005 "D:\games\HoMM 4 Complete\maps\arena.h4c"
```
Доступные ключи шаблонов: `duel`, `jebus`, `4p`, `one-island`, `four-islands`, `two-continents`, `highland-lake`, `portal-arena` (или любой путь к `.json`).
Флаги: `--coop2v2`, `--underground`, `--anti-steal`.

---

## 3. Ключевые технические факты формата `.h4c` (v29 WoW / Equilibris 3.51)

Эти детали проверены по официальным картам (`Bandits of the Rifen Maze`, `Cross Island`, `Beyond the lake`, `Ice Age`, `Demonary of Doom`) и гарантируют отсутствие крашей в редакторе `c_e_mod.exe` и игре:

1. **Координаты объектов:** в `.h4c` записываются в порядке **`(Row = Y, Col = X, Level = Z)`** — сначала `Y`, потом `X`! Якорь многоклеточных объектов — **верхний (северный) угол** `(x, y)`, тело растёт в `[x..x+W-1] × [y..y+H-1]`.
2. **Порядок слоёв при `Levels = 2`:** `[Tiles Z=0][Tiles Z=1][Elevation Z=0][Elevation Z=1]`.
3. **Размеры сетки высот:** `2*H^2 + 6*H + 1` байт (`H = MapSize / 2`: S=3117, M=12009, L=26677, XL=47121). Вся поверхность одного водоёма обязана лежать на строго одном уровне высоты.
4. **Приоритеты и варианты оверлеев ландшафта (`H4AutoTiler.cs`):**
   - Приоритет: `Water (0x00) < Rivers (0x09..0x0B) < Land (Grass..Dirt..Special)`.
   - На клетках воды/реки (берег поверх воды): `Variant = 0x05..0x09`.
   - На клетках суши по выпуклым углам воды/реки: `Variant = 0x00..0x04`.
   - Между разными типами суши: `Variant = 0x0F..0x13`.
   - Дорожные краевые оверлеи (`RoadEdgeMaskMap`) ставятся **только** во внутренних диагональных углах дороги.
5. **Проверенные v29 `TypeId` и `DefName`:**
   - `random_town`: `72 (0x48)`, `castle.Random Town R`
   - `random_creature_dwelling`: `61 (0x3D)`, `creature generators.Random Creature 2x1 / 2x2 / 2x3 / 3x3`
   - `random_shrine`: `67 (0x43)`, `shrines.Random 1..5`
   - `shipyard`: `81 (0x51)`, `miscellaneous.Shipyard R`
   - `gateway` (двусторонний портал): `33 (0x21)`, `movement modifiers.Gateways.Gateway 1..6`
   - `teleporter_entrance` / `teleporter_exit`: `90 (0x5A)` / `91 (0x5B)`, `movement modifiers.Teleporters.In/Out.{Blue|Red|Purple}` (каналы `2/3/5`)
   - `whirlpool`: `104 (0x68)`, `movement modifiers.whirlpool`
   - `subterranean_gate`: `86 (0x56)`, `movement modifiers.Evil_Tunnel_Down` (`Z=0`) / `Evil_Tunnel_Up` (`Z=1`)
   - `decorative`: `22 (0x16)`, `creature_bank`: `20 (0x14)`, `bridge`: `10 (0x0A)`, `mine`: `44 (0x2C)`
6. **Команды (`Teams`):** битовая маска игроков (`0x03` = Красный+Синий, `0x0C` = Зелёный+Оранжевый). Для режима 2v2 Co-op у ИИ-игроков ставится `CanBeHuman = false`.

---

## 4. Что уже реализовано и что можно развивать дальше

### Уже готово
- Полный цикл генерации для **Equilibris 3.51** и **HoMM 4 Complete** с учётом балансных отличий Equilibris.
- **5 режимов географии:** `InlandLakes`, `OneBigIsland`, `FourIslands` (продлены до краёв + центральный атолл), `TwoContinents`, `HighlandLake` (горное плато с озером и 4 реками).
- **8 редактируемых JSON-шаблонов**, включая `Crossroads 4P` с союзниками рядом для **2v2 Co-op Hotseat**, `FourIslands`, `PortalArena`.
- **Подземелье (Z=1)** с парными входами `Evil_Tunnel`, пещерными камерами, тоннелями, подземным городом и лутом.
- **Порталы** (двусторонние, односторонние, морские водовороты), **Верфи**, авто-мосты, органические озёра и извилистые реки.
- **Режим «Антивор»** (опциональный: охрана стоит прямо на клетке с артефактом/ресурсом).
- **HiDPI WinForms GUI** с квадратным 2D-превью (развёрнутым на 45° как в игре) и переключением `Z=0 / Z=1`.

### Идеи для следующих этапов
1. **Скрипты и Лавка скупки артефактов (`H4ScriptBuilder`):** генерация квестовой хижины, скупающей ненужные артефакты за % от их стоимости из `table.artifacts.h4d` (цены читаются отдельно для Classic и Equilibris).
2. **Расширение каталога объектов:** добавить ещё больше нейтральных построек (университеты, арены, конюшни, магические источники, обелиски/Грааль, специфические объекты Equilibris).
3. **Улучшение 2v2 Co-op шаблонов:** тонкая настройка стартовых ресурсов/героев, предпросмотр зон и редактирование параметров зон прямо в GUI.
4. **Подземные реки/лавовые озёра и межуровневые порталы (`Z=0 <-> Z=1`).**
