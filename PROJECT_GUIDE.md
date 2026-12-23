# H4RMG Studio (`v1.22`) — Architecture & Developer Guide

A modern **Random Map Generator (RMG)** and **Windows Desktop Studio GUI** for **Heroes of Might and Magic IV**, supporting both major editions:
- **HoMM 4 Complete (Winds of War)**
- **Equilibris 3.51**

Written in **C# (.NET 10)** with zero external NuGet dependencies (builds offline in ~4–6 seconds and publishes to a single self-contained Windows x64 portable `.exe`).

---

## 1. Repository Structure

```text
H4RMG-Studio/
├── H4Project.sln                              # Main .NET 10 solution
├── README.md                                  # Project overview & quick start
├── PROJECT_GUIDE.md                           # Architecture & binary format reference (this file)
├── src/
│   ├── H4Core/                                # HoMM 4 binary format library (.h4r, .h4d, .h4c, scripts)
│   │   ├── Archives/H4RArchive.cs             # H4R v5 archive reader (heroes4.h4r / equi.h4r / new_mod.h4r)
│   │   ├── Tables/H4Table.cs                  # Binary table.*.h4d parser
│   │   ├── Data/H4GameDatabase.cs             # Creature & 100% playable artifact database (Complete & Equilibris)
│   │   └── Maps/
│   │       ├── H4Enums.cs                     # Map sizes (76/152/228/304), players, terrains, roads, CaveStone
│   │       ├── H4Tile.cs                      # Tiles, TerrainOverlays, RoadOverlays, elevation layer
│   │       ├── H4GridGeometry.cs              # HoMM 4 diamond grid coordinate mapping
│   │       ├── H4Objects.cs                   # All map object types (towns, shipyards, schools, bombs, quests...)
│   │       ├── H4Scripts.cs                   # Binary HoMM 4 script AST compiler & H4ScriptBuilder
│   │       ├── H4Localization.cs              # Map text & event localization (EN / RU CP1251)
│   │       └── H4MapIO.cs                     # Binary .h4c serializer (v29 WoW / Equilibris 3.51)
│   ├── H4Rmg/                                 # Procedural map generation engine
│   │   ├── Catalog/
│   │   │   ├── H4ArtifactCatalog.cs           # Artifact tiers, themes, and Complete/Equilibris filtering
│   │   │   ├── H4DecorCatalog.cs              # Verified decor catalog (mountains, trees, walls, fences...)
│   │   │   ├── H4BiomeRegistry.cs             # 30 base biomes + snow/non-snow decor pool filtering
│   │   │   ├── H4MicroBiomeRegistry.cs        # 50+ themed micro-biomes (fortresses, pastures, groves, vaults)
│   │   │   ├── H4ObjectCatalog.cs             # Buildings, schools (official SkillMasks), bridges, forts, fences, guards
│   │   │   └── RmgSpawnWeights.cs             # Spawn weights loaded from templates/spawn_weights.json
│   │   ├── Templates/RmgTemplate.cs           # Template models, 10 GeographyModes, dynamic 2–6P layout builder
│   │   └── Engine/
│   │       ├── H4OverlayTables.cs             # Transition mask lookup tables (trained on 87 official maps)
│   │       ├── H4AutoTiler.cs                 # Shoreline/river/road auto-tiling & biome micro-relief
│   │       ├── H4RoadRouter.cs                # Elevation-aware A* road router avoiding structures
│   │       ├── H4MapGenerator.cs              # Main pipeline (zones, geography, labyrinth, loot, post-processing)
│   │       ├── H4MapGenerator.Rivers.cs       # Tributary hydrology, cliff waterfalls, dry-shore shipyard validator
│   │       ├── H4MapGenerator.MicroBiomes.cs  # Chained shared-wall micro-biomes, stone forts & fence pens
│   │       ├── H4MapGenerator.Underground.cs  # Underground Z=1 (branching labyrinth / pocket caves + mega-dungeon)
│   │       ├── H4MapGenerator.Events.cs       # Dynamic victory modes, RPG events, organic bomb backdoors, world weeks, BFS pruner
│   │       └── H4MapGenerator.Showcases.cs    # Visual QA showcases & compact QA TestBench generator
│   ├── H4Cli/Program.cs                       # CLI tool (batch generation, .h4r/.h4c inspection, qa-bench)
│   └── H4RmgGui/                              # Windows Desktop GUI (WinForms, .NET 10, PerMonitorV2 HiDPI)
│       ├── MainForm.cs                        # Main studio window (players, geography, style, alliances, EN/RU)
│       ├── MapPreviewRenderer.cs              # Interactive 2D minimap preview (portal links, bosses, hover inspection, Z=0 & Z=1)
│       ├── SettingsDialogs.cs                 # Fine-Tuning sliders, 11 starter guarantees, balance, scripts, alliances
│       └── CatalogDialogs.cs                  # Biome, Building, Artifact, and Artifact Buyer price dialogs
├── templates/                                 # Editable JSON map templates, artifact_prices.json, spawn_weights.json
└── docs/                                      # .h4c binary format reference (h4c_spec_ref.txt, RMGScripts.c)
```

---

## 2. Build & Publish

### Build Desktop GUI
```powershell
dotnet build src/H4RmgGui/H4RmgGui.csproj -c Release
```

### Publish Single-File Portable Executable (Windows x64, no .NET install required)
```powershell
dotnet publish src/H4RmgGui/H4RmgGui.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -o dist/H4RMG_Studio_Portable
```
Copy `templates/*.json` into `dist/H4RMG_Studio_Portable/templates/` alongside `H4RmgGui.exe`.

### CLI Commands (`H4Cli`)
```powershell
# Generate a map: generate <equi|complete> <template|path.json> <seed> <out.h4c> [flags]
dotnet run --project src/H4Cli/H4Cli.csproj -c Release -- generate equi templates/4p.json 2026 out/map.h4c --coop2v2 --underground

# Generate the compact visual QA TestBench (bridges, forts, fences, DryGrass, sealed bomb vault)
dotnet run --project src/H4Cli/H4Cli.csproj -c Release -- qa-bench Samples/QA_TestBench.h4c

# Inspect .h4r archive entries
dotnet run --project src/H4Cli/H4Cli.csproj -c Release -- h4r-list "Data/heroes4.h4r" font
```

---

## 3. Verified Binary Format Notes (`.h4c` v29 & `.h4r` v5)

All details below are verified directly against official HoMM 4 maps (`Beebee and the Three Pigs`, `Cross Island`, `Death from Above`, `Danger in the Trees`, `Three Queens`, `Beyond the lake`):

1. **Object Coordinates:** Stored in **`(Row = Y, Col = X, Level = Z)`** order (`Y` first, `X` second). Multi-tile object anchors sit at the top-north corner `(x, y)` and extend across `[x..x+W-1] × [y..y+H-1]`.
2. **Two-Layer Order (`Levels = 2`):** `[Tiles Z=0][Tiles Z=1][Elevation Z=0][Elevation Z=1]`.
3. **Elevation Grid Size:** `2*H^2 + 6*H + 1` bytes (`H = MapSize / 2`: S=3117, M=12009, L=26677, XL=47121). Every water body shares a flat elevation level; coastlines are smoothed to eliminate 1-tile water fingers (`cardWater <= 1`) and 1-tile land spikes (`cardWater >= 3`) unsupported by the shoreline tileset.
4. **Long Stone Bridges (`PlaceBridgeSpan`):**
   - Always oriented perpendicular to the river (shortest true bank-to-bank span).
   - `min`-side ramp (`ramp 3` along X / `ramp 2` along Y) sits at **`firstWater - 1` (dry land)** and spans 2 tiles `[firstWater - 1, firstWater]`.
   - Interior spans (`Bridge 1a` / `Bridge 2a`) cover `firstWater + 1 .. lastWater - 1`.
   - `max`-side ramp (`ramp 1` / `ramp 4`) sits at **`lastWater` (water)** and exits onto dry land `lastWater + 1`.
5. **Shipyards (`H4ShipyardObject`):**
   - `Shipyard R` (`FaceRight = true`): dry land on `[x..x+2] × [y..y+2]` + approach `(x-1, y+1)`; open water at `x+3..x+4`.
   - `Shipyard` (`FaceRight = false`): dry land on `[x..x+2] × [y..y+1]` + entrance `(x+1, y+2)` + approach `(x+1, y-1)`; open water at `y+3..y+4`.
6. **Stone Fortresses & Wooden Fences (`H4ObjectCatalog`):**
   - `Walls.{Evil|Regular}` (`TypeId=22`, `SubTypeId=39 "wall"`): `.01` runs along `X`, `.02` runs along `Y`, `.03` is the 90° corner tower. A real `H4GarrisonObject` (`Garrison_Evil_R` / `Garrison R`) fits cleanly inside a 3-tile wall opening.
   - `Walls.Fence.*` (`TypeId=46 "nothing"`): corner posts `Top`/`Right`/`Left`/`Bottom` + rails `NE`, `SW`, `SE` (`x0-1`), `NW` (`x1+1`).
7. **Skill Schools (`H4SchoolObject`, 6-byte `SkillMask`):**
   - Official masks: `Magic University` (`00 00 00 E0 FF 0F`), `War College` (`00 00 FE 1F 00 00`), `School of Magic` / `Witch's Hut` (`00 F0 01 00 00 00`), `School of War` / `Beastmaster's Hut` (`00 0F 00 00 00 00`), `Library` (`00 F0 01 E0 FF 0F`), `Veteran's Guild` (`00 0F FE 1F 00 00`).
8. **Binary Scripts (`H4Scripts.cs`):**
   - The `"player"` expression MUST be followed by a 1-byte target (`0x01`).
   - Town `EnteredEvent` is slot `1` of the 4 town event slots (used for Grail installation in any town).
   - `H4PlacedEvent.HumanAiFlags = 0x01` (Human players only) so interactive RPG events never pop up during AI turns.
   - Multiple `H4BombObject` instances sharing the same `BombName` detonate simultaneously on a single `H4ActDetonate(BombName)`.
9. **Cyrillic Support & ANSI Paths:**
   - The ANSI HoMM 4 engine and Campaign Editor reject non-ASCII filenames; `MainForm` automatically transliterates `.h4c` filenames to ASCII while preserving Russian CP1251 titles/texts inside the map.
   - An optional GZIP-compressed H4R v5 Cyrillic font patch (`new_mod.h4r` for Equilibris / `new.h4r` for Complete, `flags = 3`, 21 `.h4d` fonts built on `Palatino Linotype Bold` + `Tahoma`) is provided in Releases.

---

## 4. Implemented Feature Summary (`v1.20`)

- **Players & Alliances:** 2–6 players with flexible teams (FFA, 2v2, 3v3, 2v2v2, Human/AI configuration).
- **10 Geography Modes:** `InlandLakes`, `OneBigIsland`, `FourIslands`, `TwoContinents`, `HighlandLake`, `InlandSea`, `Archipelago`, `RingWorld`, `FractalPangaea`, `Fjords` (organic domain-warped fjords).
- **5 Zone Styles:** `Classic`, `Jebus`, `Scarce`, `Asymmetric`, `PortalArena`, plus custom JSON templates.
- **30 Base Biomes & 50+ Micro-Biomes:** Chained shared-wall compounds, straight-lined stone fortresses with garrisons, wooden fence pastures, and a 100%-connected graph-based surface labyrinth (`Growing Tree DFS + 24% loops`) with homogeneous walls and dead-end treasure pockets.
- **Underground (`Z=1`):** `BranchingLabyrinth`, `PocketCaves` (with Mega-Dungeon breakthrough chance), and `AutoMixed`, paired subterranean gates, and secret portal vaults.
- **Hydrology & Oceans:** Tributary river networks steering clear of towns, cliff-backed waterfalls, perpendicular bridges with stitched roads, verified dry-shore shipyards, and Pirate Ships + wild swimming Sea Monsters & Mermaids (enabled by default; roam when Wandering Armies is enabled).
- **Scripts & Dynamic Victory Modes:** *Citadel of Eternity* (7-day hold countdown), *Grail Installation* (any town), *Central Boss Lair*, *Artifact Buyer Shop* (100% playable artifacts), *Seer's Hut Mini-Quests* (Alchemist & Bounty Hunter), *Dwarven Demolition Sealed Vault*, *Timed Center Pass Earthquake* (Days 18–25), Pandora's Boxes, and Roadside RPG Encounters.
- **Desktop GUI:** Auto-persisted preferences (`templates/rmg_preferences.json`), 11 guaranteed starter checkboxes, Biome/Building/Artifact selectors, optional beta non-standard academy skills toggle, and full EN/RU localization.
