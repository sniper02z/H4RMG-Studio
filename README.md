# H4RMG Studio (`v1.25.3`)

A modern, zero-dependency **C# (.NET 10) Random Map Generator & Windows Desktop GUI** for **Heroes of Might and Magic IV** (`Complete / Winds of War` & `Equilibris 3.51`).

## Features

- **Flexible Map Generation:**
  - **2–6 Players** with customizable **Teams & Alliances** (FFA, 2v2, 3v3, 2v2v2, Human/AI slots).
  - **10 Geography Modes:** Inland Lakes, One Big Island, Four Islands, Two Continents, Highland Lake, Inland Sea, Archipelago, Ring World, Fractal Pangaea, and organic Domain-Warped Fjords.
  - **7 Zone & Scenario Styles:** Classic, Jebus (rich central hub), Scarce Frontier, Asymmetric, Portal Arena, **Valley Siege** (fortified central defender vs outer attackers), and **Heartland Expedition** (outer-rim race into a giant central treasury).
  - **30 Base Biomes & 50+ Micro-Biomes:** Chained shared-wall compounds, straight-lined stone fortresses with garrisons, wooden fence pastures, and a 100%-connected graph-based surface labyrinth.
  - **Underground Layer:** Branching labyrinth caves, pocket caves with mega-dungeon breakthroughs, paired subterranean gates, and secret portal vaults.
  - **Realistic Hydrology:** Tributary river networks, cliff-backed waterfalls, perpendicular stone/wood bridges with stitched roads, verified dry-shore shipyards, and pirate ships / swimming sea monsters.
- **Native HoMM 4 Scripting Engine (`H4Core`):**
  - Dynamic Victory Conditions: **Citadel of Eternity** (7-day King-of-the-Hill hold countdown), **Grail Installation**, and **Central Boss Lair**.
  - **Neutral Hero-Bosses in Treasure Vaults:** High-level custom-named neutral heroes with class-matched skills, spellbooks, escort armies, and 2–3 equipped Major/Relic artifacts that drop on defeat.
  - **Multiplayer Balance (Fair PvP) + Imba Spell Bans:** Optional competitive mode equalizing neutral towns, mini-biomes, power-ups, loot budgets, and banning 13 PvP-broken spells (`Hypnotize`, `Berserk`, `Town Gate`, `Phantom Image`, `Vampiric Touch`, `Mass Slow`, `Sanctuary`, `Cat Reflexes`, `Water Walk`, `Summon Water Elemental`, `Hand of Death`, `Raise Vampires`, `Summon Phoenix`).
  - **Artifact Buyer Shop** (supports 100% of playable artifacts), **Seer's Hut Mini-Quests** (Alchemist's Hut, Bounty Hunter's Lodge), **Organic Situational Bomb Events** (0–2 per map: Dwarven Sappers blasting backdoors into guarded/gated mini-biomes or clearing BFS-verified blocked passes), **Living World Events** (*Month / Week of Gold Rush, Rich Harvest, Arcane Convergence, Dark Eclipse...*), **Pandora's Boxes**, and **Roadside RPG Events** (Human-only triggers).
  - Delayed AI weekly economic scaling (Weeks 3 & 5+).
- **Desktop Studio UI (`H4RmgGui`):**
  - **Interactive 2D Square Preview (Surface & Underground):** Mouse-wheel zoom (`1x–4.5x`), left-drag pan, paired portal link lines, Boss Hero & Blast Point markers, and live hover inspection bar (coordinates, terrain, mini-biome, towns, mines, portals, bosses).
  - Fine-Tuning sliders (Resources, Artifacts, Guards, Forests, Mountains, Decor, Mini-biomes), 11 guaranteed starter checkboxes, Building/Biome/Artifact selectors, and 100% EN/RU localization across all dialogs.

## Project Structure

- `src/H4Core` — Native `.h4c` map & `.h4r` archive reader/writer, tile auto-tiler tables, binary script AST compiler.
- `src/H4Rmg` — Procedural map generator engine, biomes, micro-biomes, rivers/bridges, road A* router, underground, and RPG events.
- `src/H4RmgGui` — Windows Forms (.NET 10, PerMonitorV2 HiDPI) desktop GUI (`H4RMG Studio`).
- `src/H4Cli` — Command-line inspection, showcase, and batch generation tool.
- `templates/` — Built-in JSON map templates, artifact prices, and spawn weights.

## Build & Run

Requires **.NET 10 SDK** (Windows for `H4RmgGui`; zero external NuGet dependencies):

```powershell
# Build Desktop GUI
dotnet build src/H4RmgGui/H4RmgGui.csproj -c Release

# Publish single-file portable executable
dotnet publish src/H4RmgGui/H4RmgGui.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist/H4RMG_Studio_Portable
```

See [PROJECT_GUIDE.md](PROJECT_GUIDE.md) for architecture details and HoMM 4 `.h4c` binary format notes.
