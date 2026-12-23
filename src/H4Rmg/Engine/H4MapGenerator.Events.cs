using H4Core.Data;
using H4Core.Maps;
using H4Rmg.Catalog;
using H4Rmg.Templates;

namespace H4Rmg.Engine;

public sealed partial class H4MapGenerator
{
    /// <summary>
    /// Pass 5: BFS Unreachable Object Rescue & Prune.
    /// Runs BFS from all PlayerStart town gates across walkable tiles; any non-decorative object
    /// trapped inside a sealed mountain pocket is cleanly removed so zero unreachable items remain!
    /// </summary>
    private static void RescueOrPruneUnreachableObjects(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom, bool[,] blocked,
        List<(int X, int Y)> startGates, bool isOceanMap)
    {
        if (startGates.Count == 0) return;
        int size = geom.Size;

        var bridgeSet = new HashSet<(int X, int Y)>();
        var portalsByChannel = new Dictionary<int, List<H4PortalObject>>();
        foreach (var o in map.Objects)
        {
            if (o.Z != 0) continue;
            if (o is H4AlignedObject ao && ao.TypeName == "bridge")
                bridgeSet.Add((ao.X, ao.Y));
            else if (o is H4PortalObject po)
            {
                if (!portalsByChannel.TryGetValue(po.Channel, out var list))
                    portalsByChannel[po.Channel] = list = new List<H4PortalObject>();
                list.Add(po);
            }
        }

        var reachable = new bool[size, size];
        var q = new Queue<(int X, int Y)>();
        var visitedPortalChannels = new HashSet<int>();
        foreach (var g in startGates)
        {
            if (geom.IsInside(g.X, g.Y) && !reachable[g.X, g.Y])
            {
                reachable[g.X, g.Y] = true;
                q.Enqueue(g);
            }
        }

        void EnqueuePortalExits(int ch)
        {
            if (!visitedPortalChannels.Add(ch) || !portalsByChannel.TryGetValue(ch, out var exits)) return;
            foreach (var p in exits)
            {
                for (int dy = -2; dy <= 3; dy++)
                for (int dx = -2; dx <= 3; dx++)
                {
                    int ex = p.X + dx, ey = p.Y + dy;
                    if (!geom.IsInside(ex, ey) || reachable[ex, ey] || blocked[ex, ey]) continue;
                    var et = geom.GetTile(layer, ex, ey).Terrain;
                    if (et is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
                    reachable[ex, ey] = true;
                    q.Enqueue((ex, ey));
                }
            }
        }

        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
            {
                int nx = x + dx, ny = y + dy;
                if (!geom.IsInside(nx, ny) || reachable[nx, ny]) continue;
                var t = geom.GetTile(layer, nx, ny).Terrain;
                bool isWaterTile = t is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver;
                if (isWaterTile)
                {
                    if (!isOceanMap && !bridgeSet.Contains((nx, ny))) continue;
                }
                else if (blocked[nx, ny])
                {
                    continue;
                }
                reachable[nx, ny] = true;
                q.Enqueue((nx, ny));
            }
            // Traverse Two-Way Gateways & One-Way Teleporters so Portal Arena zones stay reachable!
            foreach (var kv in portalsByChannel)
            {
                if (visitedPortalChannels.Contains(kv.Key)) continue;
                foreach (var p in kv.Value)
                {
                    if (p.Kind != H4PortalKind.OneWayOut && Math.Abs(p.X - x) <= 2 && Math.Abs(p.Y - y) <= 2)
                    {
                        EnqueuePortalExits(kv.Key);
                        break;
                    }
                }
            }
        }

        bool IsObjectReachable(H4MapObject obj)
        {
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int nx = obj.X + dx, ny = obj.Y + dy;
                if (geom.IsInside(nx, ny) && reachable[nx, ny]) return true;
            }
            return false;
        }

        map.Objects.RemoveAll(o =>
        {
            if (o.Z != 0) return false;
            if (o is H4TownObject or H4RandomTownObject or H4SubterraneanGateObject or H4PortalObject or H4ShipyardObject or H4LighthouseObject or H4WhirlpoolObject)
                return false;
            if (o is H4AlignedObject ao)
            {
                if (ao.TypeName is "decorative" or "bridge" or "ferry" or "flotsam" or "buoy" or "dolphin_school" or "oyster" or "shipwreck_survivor" or "cartographer")
                    return false;
                if (ao.TypeName == "creature_bank" && ao.SubTypeName is "derelict_ship" or "shipwreck" or "pirate_islands")
                    return false;
            }
            if (o is H4ArmyObject army)
            {
                // Preserve Pirate Ships AND wild swimming Sea Monsters (52) / Mermaids (38) on water tiles!
                if (army.ShipAlignment != 0xFF) return false;
                if (army.Stacks.Any(s => s.CreatureId is 38 or 52)) return false;
                if (geom.IsInside(army.X, army.Y) &&
                    geom.GetTile(layer, army.X, army.Y).Terrain is H4Terrain.WaterDeep or H4Terrain.WaterShallow)
                    return false;
            }
            return !IsObjectReachable(o);
        });
    }

    /// <summary>
    /// Curated, SPARSE RPG Random Events (strictly ~8-12 total surprises per map so every discovery feels special!):
    /// 1) Pandora's Boxes (2-4 per map, 7 distinct outcomes: treasure, curse, artifact, ambush, gamble, hero level+HP, captive soldiers)
    /// 2) Living Decorations (at most 1 of each: Bone Ambush+Bomb, Gargoyle Column+Bomb, Burned Village Survivors, Farm Wolf Raid, Mystic Mushroom/Geyser Blessing)
    /// 3) Organic Demolition / Bomb Events (0..2 per map, situational: guarded/gated mini-biome backdoor OR BFS-verified blocked mountain/forest pass!)
    /// 4) Roadside Encounters (2 per map: Hermit Artifact Gift, Highwaymen Toll, Ancient Altar of Power, Assassin Ambush, Festival)
    /// 5) World Courier Timed Event (1 per map for human players!)
    /// </summary>
    private void PopulateRandomEventsAndPandorasBoxes(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom, RmgTemplate tpl,
        bool[,] occupied, bool[,] blocked, bool[,] roadMask, bool[,] isBorder,
        List<(int X, int Y)> townCenters, List<PlacedMicroBiomeInfo> placedMicroBiomes,
        RmgGenerationOptions opts, Random rng)
    {
        bool ru = opts.Language == H4Language.Russian;
        bool isEqui = opts.Profile == H4GameProfile.Equilibris351;
        int size = geom.Size;
        int eventSeq = 1;
        var evOpts = opts.RandomEvents ?? new RandomEventOptions();
        int totalEvBudget = Math.Clamp(evOpts.TotalEvents, 0, 15);

        // Distribute totalEvBudget cleanly across the enabled encounter categories (Pandora, Living Decor, Roadside)!
        var enabledCats = new List<int>(); // 0=Pandora, 1=LivingDecor, 2=Roadside
        if (evOpts.EnablePandorasBoxes) enabledCats.Add(0);
        if (evOpts.EnableLivingDecor) enabledCats.Add(1);
        if (evOpts.EnableRoadsideEncounters) enabledCats.Add(2);
        int targetBoxes = 0, targetDecor = 0, targetRoad = 0;
        if (enabledCats.Count > 0 && totalEvBudget > 0)
        {
            var shuffledCats = enabledCats.OrderBy(_ => rng.Next()).ToList();
            for (int k = 0; k < totalEvBudget; k++)
            {
                int cat = shuffledCats[k % shuffledCats.Count];
                if (cat == 0) targetBoxes++;
                else if (cat == 1) targetDecor++;
                else targetRoad++;
            }
        }
        targetBoxes = Math.Min(targetBoxes, 5);
        targetDecor = Math.Min(targetDecor, 6);
        targetRoad  = Math.Min(targetRoad, 5);

        ushort PickSafeArtifactId(int minTier, int maxTier)
        {
            var pool = H4ArtifactCatalog.All
                .Where(a => (!a.IsEquilibrisOnly || isEqui) && a.Tier >= minTier && a.Tier <= maxTier && a.ArtifactId is not (124 or 166) && a.ArtifactId < 248)
                .ToList();
            if (pool.Count == 0) return 91; // Horseshoe fallback
            return pool[rng.Next(pool.Count)].ArtifactId;
        }

        // === 1. PANDORA'S BOXES (budgeted by evOpts.TotalEvents & EnablePandorasBoxes!) ===
        var boxSpots = new List<(int X, int Y)>();
        var boxOutcomes = Enumerable.Range(0, 7).OrderBy(_ => rng.Next()).ToList();
        for (int tries = 0; tries < 200 && boxSpots.Count < targetBoxes; tries++)
        {
            int x = rng.Next(12, size - 12);
            int y = rng.Next(12, size - 12);
            if (!geom.IsInsideWithMargin(x, y, 8) || occupied[x, y] || blocked[x, y] || roadMask[x, y] || isBorder[x, y]) continue;
            var t = geom.GetTile(layer, x, y).Terrain;
            if (t is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
            if (townCenters.Any(tc => (tc.X - x) * (tc.X - x) + (tc.Y - y) * (tc.Y - y) < 169)) continue;
            if (boxSpots.Any(b => (b.X - x) * (b.X - x) + (b.Y - y) * (b.Y - y) < 480)) continue;

            string evName = $"Pandora #{eventSeq++}";
            int roll = boxOutcomes[boxSpots.Count % boxOutcomes.Count];
            H4PlacedEvent pe = roll switch
            {
                0 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Вы открываете шкатулку Пандоры — внутри забытая сокровищница (+3500 золота, +4 кристалла, +4 самоцвета)!"
                        : "You open Pandora's Box and uncover a forgotten treasury (+3,500 Gold, +4 Crystal, +4 Gems)!",
                    Gold = 3500, Crystal = 4, Gems = 4,
                    Script = new H4ActSeq([new H4ActRemThis()])
                },
                1 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Из шкатулки Пандоры вырывается дух жадности! Ваша казна пустеет на 1500 золота."
                        : "A greedy spirit bursts from Pandora's Box! Your treasury loses 1,500 Gold.",
                    Gold = -1500,
                    Script = new H4ActSeq([new H4ActRemThis()])
                },
                2 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Внутри шкатулки Пандоры лежит древний артефакт, завёрнутый в бархат!"
                        : "Inside Pandora's Box lies an ancient artifact wrapped in velvet!",
                    Script = new H4ActSeq([new H4ActGiveArtifact(PickSafeArtifactId(2, 3)), new H4ActRemThis()])
                },
                3 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Ловушка! Из шкатулки Пандоры вырываются древние стражи! Одолейте их ради реликвии."
                        : "Ambush! Ancient guardians burst from Pandora's Box! Defeat them to claim the relic.",
                    Script = new H4ActSeq([
                        new H4ActCombat([(61, 6), (25, 10)],
                            WinAction: new H4ActSeq([new H4ActGiveArtifact(PickSafeArtifactId(3, 4)), new H4ActRemThis()]),
                            LossAction: new H4ActNoOp())
                    ])
                },
                4 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = "",
                    Script = new H4ActSeq([
                        new H4ActAsk(
                            ru ? "Шкатулка Пандоры требует жертву в 1500 золота в обмен на таинственный артефакт. Заплатить?"
                               : "Pandora's Box demands 1,500 Gold in exchange for a mystery artifact. Pay?",
                            YesAction: new H4ActIf(
                                new H4CondMaterialsGte(0, 1500),
                                new H4ActSeq([new H4ActTakeMaterial(Gold: 1500), new H4ActGiveArtifact(PickSafeArtifactId(3, 4)), new H4ActRemThis()]),
                                new H4ActText(ru ? "У вас недостаточно золота (нужно 1500)." : "You do not have enough Gold (1,500 required).")),
                            NoAction: new H4ActNoOp())
                    ])
                },
                5 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Ослепительный свет из шкатулки наполняет вашего героя древней силой (+1 уровень и +30 к здоровью навсегда)!"
                        : "Radiant light from Pandora's Box empowers your hero (+1 Level and +30 permanent Max HP)!",
                    Script = new H4ActSeq([new H4ActIncLevel(1), new H4ActIncMaxHp(30), new H4ActRemThis()])
                },
                _ => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Вы разрушаете чары шкатулки и освобождаете пленённых воинов — они с радостью присоединяются к вашей армии!"
                        : "You shatter the box's spell and free captive warriors — they eagerly join your army!",
                    Script = new H4ActSeq([new H4ActGiveCreature(20, 12), new H4ActRemThis()]) // 12 Elves
                }
            };

            map.PlacedEvents.Add(pe);
            map.Objects.Add(new H4PandorasBoxObject { X = x, Y = y, Z = 0, EventName = evName });
            occupied[x, y] = true;
            boxSpots.Add((x, y));
        }

        // === 2. LIVING DECORATIONS & DEMOLITION SHORTCUT (budgeted by targetDecor!) ===
        var triggerSpots = new List<(int X, int Y)>();
        bool CanPlaceTrigger(int tx, int ty)
        {
            if (!geom.IsInsideWithMargin(tx, ty, 7) || blocked[tx, ty]) return false;
            var t = geom.GetTile(layer, tx, ty).Terrain;
            if (t is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) return false;
            if (townCenters.Any(tc => (tc.X - tx) * (tc.X - tx) + (tc.Y - ty) * (tc.Y - ty) < 144)) return false;
            if (triggerSpots.Any(p => (p.X - tx) * (p.X - tx) + (p.Y - ty) * (p.Y - ty) < 360)) return false;
            return true;
        }

        int decorPlaced = 0;
        bool TryPlaceNearDecor(string subType, Func<H4AlignedObject, int, int, bool> builder)
        {
            if (decorPlaced >= targetDecor) return false;
            var cands = map.Objects.OfType<H4AlignedObject>()
                .Where(o => o.Z == 0 && o.TypeName == "decorative" && o.SubTypeName == subType)
                .OrderBy(_ => rng.Next()).Take(16).ToList();
            foreach (var dec in cands)
            {
                foreach (var (dx, dy) in H4GridGeometry.Dirs4)
                {
                    int tx = dec.X + dx, ty = dec.Y + dy;
                    if (!CanPlaceTrigger(tx, ty)) continue;
                    if (builder(dec, tx, ty))
                    {
                        triggerSpots.Add((tx, ty));
                        decorPlaced++;
                        return true;
                    }
                }
            }
            return false;
        }

        // Shuffle which living-decor encounters get tried first so every map feels fresh when targetDecor is 1..2!
        var decorOrder = Enumerable.Range(0, 5).OrderBy(_ => rng.Next()).ToList();
        foreach (int dk in decorOrder)
        {
            if (decorPlaced >= targetDecor) break;
            if (dk == 0)
            {
                // (a) Undead Bone Ambush (detonates bones on win!)
                TryPlaceNearDecor("skeleton", (sk, tx, ty) =>
        {
            string evName = $"BoneAmbush #{eventSeq++}";
            string bombName = $"BoneBomb_{eventSeq}";
            bool dragon = rng.NextDouble() < 0.30;
            var stacks = dragon
                ? new List<(ushort, ushort)> { (7, 1), (53, 18) }
                : new List<(ushort, ushort)> { (53, 28), (25, 8) };
            map.PlacedEvents.Add(new H4PlacedEvent
            {
                Name = evName,
                Message = ru
                    ? (dragon ? "Древние кости приходят в движение — из земли поднимается Костяной дракон и его свита!"
                              : "Когда вы проходите мимо костей, они внезапно оживают — засада нежити!")
                    : (dragon ? "The ancient bones rattle and fuse — a Bone Dragon and its retinue rise!"
                              : "As you pass the scattered bones, they suddenly spring to life — an undead ambush!"),
                Script = new H4ActSeq([
                    new H4ActCombat(stacks,
                        WinAction: new H4ActSeq([new H4ActDetonate(bombName), new H4ActGiveMaterial(Gold: dragon ? 2500 : 1200), new H4ActRemEvent()]),
                        LossAction: new H4ActNoOp())
                ])
            });
            map.Objects.Add(new H4BombObject { X = sk.X, Y = sk.Y, Z = 0, BombName = bombName });
            map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
            return true;
                });
            }
            else if (dk == 1)
            {
                // (b) Gargoyle Column Ambush (detonates column on win!)
                TryPlaceNearDecor("column", (col, tx, ty) =>
        {
            string evName = $"GargoyleAmbush #{eventSeq++}";
            string bombName = $"ColBomb_{eventSeq}";
            map.PlacedEvents.Add(new H4PlacedEvent
            {
                Name = evName,
                Message = ru
                    ? "Каменные крылья на вершине колонны трескаются — стая гаргулий пикирует на ваш отряд!"
                    : "Stone wings crack atop the ancient column — a flock of Gargoyles swoops down!",
                Script = new H4ActSeq([
                    new H4ActCombat([(23, 16)],
                        WinAction: new H4ActSeq([new H4ActDetonate(bombName), new H4ActGiveMaterial(Gold: 1000, Gems: 6), new H4ActRemEvent()]),
                        LossAction: new H4ActNoOp())
                ])
            });
            map.Objects.Add(new H4BombObject { X = col.X, Y = col.Y, Z = 0, BombName = bombName });
            map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
            return true;
                });
            }
            else if (dk == 2)
            {
                // (c) Burned Village Survivors (freed Crossbowmen join your army!)
                TryPlaceNearDecor("burned_building", (_, tx, ty) =>
        {
            string evName = $"VillageSurvivors #{eventSeq++}";
            map.PlacedEvents.Add(new H4PlacedEvent
            {
                Name = evName,
                Message = ru
                    ? "Среди пепелища сожжённой деревни вы находите выживших ополченцев — 18 арбалетчиков просятся под ваши знамёна!"
                    : "Among the ashes of the burned village you find survivors — 18 Crossbowmen rally to your banner!",
                Script = new H4ActSeq([new H4ActGiveCreature(11, 18), new H4ActRemEvent()])
            });
            map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
            return true;
                });
            }
            else if (dk == 3)
            {
                // (d) Countryside Farm Wolf Raid (ask: help farmers fight wolves for gold + level!)
                TryPlaceNearDecor("farm", (_, tx, ty) =>
        {
            string evName = $"FarmWolves #{eventSeq++}";
            map.PlacedEvents.Add(new H4PlacedEvent
            {
                Name = evName,
                Message = "",
                Script = new H4ActSeq([
                    new H4ActAsk(
                        ru ? "Местные фермеры в панике: стая волков разоряет хозяйство! Поможете прогнать зверей за награду?"
                           : "Local farmers cry for help: a wolf pack is raiding their pastures! Drive them off for a reward?",
                        YesAction: new H4ActCombat([(64, 24)],
                            WinAction: new H4ActSeq([
                                new H4ActText(ru ? "Фермеры благодарны за спасение! Вы получаете 1500 золота, а ваш герой набирается опыта (+1 уровень)."
                                                 : "The grateful farmers cheer! You receive 1,500 Gold and your hero gains +1 Level."),
                                new H4ActGiveMaterial(Gold: 1500),
                                new H4ActIncLevel(1),
                                new H4ActRemEvent()
                            ]),
                            LossAction: new H4ActNoOp()),
                        NoAction: new H4ActNoOp())
                ])
            });
            map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
            return true;
                });
            }
            else if (dk == 4)
            {
                // (e) Mystic Mushroom / Geyser Blessing (+25 Max HP or +3 Damage permanently!)
                bool placedMystic = TryPlaceNearDecor("mushroom", (_, tx, ty) =>
        {
            string evName = $"MysticGrove #{eventSeq++}";
            map.PlacedEvents.Add(new H4PlacedEvent
            {
                Name = evName,
                Message = ru
                    ? "Магические споры грибного круга окутывают героя — его жизненная сила навсегда возрастает (+25 к макс. здоровью)!"
                    : "Arcane spores from the fairy mushroom ring surround your hero (+25 permanent Max HP)!",
                Script = new H4ActSeq([new H4ActIncMaxHp(25), new H4ActRemEvent()])
            });
            map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
            return true;
        });
                if (!placedMystic)
                {
                    TryPlaceNearDecor("geyser", (_, tx, ty) =>
            {
                string evName = $"GeyserBlessing #{eventSeq++}";
                map.PlacedEvents.Add(new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Жар древнего гейзера закаляет оружие вашего героя (+3 к урону в ближнем и дальнем бою навсегда)!"
                        : "The ancient geyser's volcanic heat tempers your hero's weapons (+3 permanent Damage)!",
                    Script = new H4ActSeq([new H4ActIncDamage(3), new H4ActRemEvent()])
                });
                map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
                return true;
            });
                }
            }
        }

        // === 3. ROADSIDE ENCOUNTERS (budgeted by targetRoad — Hermit, Highwaymen, Altar, Assassin Ambush, or Festival!) ===
        var roadCells = new List<(int X, int Y)>();
        foreach (var (x, y) in geom.EnumerateAllCells())
            if (roadMask[x, y] && CanPlaceTrigger(x, y))
                roadCells.Add((x, y));

        var roadPick = Enumerable.Range(0, 5).OrderBy(_ => rng.Next()).Take(targetRoad).ToList();
        int roadPlaced = 0;
        for (int tries = 0; tries < 80 && roadPlaced < roadPick.Count && roadCells.Count > 0; tries++)
        {
            var (tx, ty) = roadCells[rng.Next(roadCells.Count)];
            if (!CanPlaceTrigger(tx, ty)) continue;
            string evName = $"RoadEvent #{eventSeq++}";
            int kind = roadPick[roadPlaced];
            H4PlacedEvent pe = kind switch
            {
                0 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Странствующий отшельник выходит из тени деревьев и безвозмездно вручает вам редкий артефакт!"
                        : "A wandering hermit steps from the roadside and gifts you a gleaming artifact!",
                    Script = new H4ActSeq([new H4ActGiveArtifact(PickSafeArtifactId(1, 2)), new H4ActRemEvent()])
                },
                1 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = "",
                    Script = new H4ActSeq([
                        new H4ActAsk(
                            ru ? "Разбойники перекрыли дорогу и требуют 800 золота за проезд. Откупиться? (Нет — вступить в бой)"
                               : "Highwaymen block the road and demand 800 Gold toll. Pay them? (No = fight!)",
                            YesAction: new H4ActSeq([new H4ActTakeMaterial(Gold: 800), new H4ActRemEvent()]),
                            NoAction: new H4ActCombat([(3, 24), (46, 14)],
                                WinAction: new H4ActSeq([new H4ActGiveMaterial(Gold: 1600), new H4ActRemEvent()]),
                                LossAction: new H4ActNoOp()))
                    ])
                },
                2 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = "",
                    Script = new H4ActSeq([
                        new H4ActAsk(
                            ru ? "Древний Алтарь Силы у дороги: пожертвовать 2000 золота ради +1 уровня и +4 к урону навсегда?"
                               : "An Ancient Altar of Power stands by the road: offer 2,000 Gold for +1 Level and +4 permanent Damage?",
                            YesAction: new H4ActIf(
                                new H4CondMaterialsGte(0, 2000),
                                new H4ActSeq([new H4ActTakeMaterial(Gold: 2000), new H4ActIncLevel(1), new H4ActIncDamage(4), new H4ActRemEvent()]),
                                new H4ActText(ru ? "Алтарь молчит — в вашей казне меньше 2000 золота." : "The altar stays silent — you have less than 2,000 Gold.")),
                            NoAction: new H4ActNoOp())
                    ])
                },
                3 => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Засада Гильдии Ассасинов! Из тени выскакивают наёмные убийцы, подосланные неизвестным заказчиком!"
                        : "Assassin's Guild Ambush! Hired killers leap from the shadows on a secret contract!",
                    Script = new H4ActSeq([
                        new H4ActCombat([(61, 4), (3, 18), (11, 12)],
                            WinAction: new H4ActSeq([
                                new H4ActText(ru ? "Ассасины повержены! В их тайнике вы находите контракт, артефакт и 2000 золота."
                                                 : "The assassins fall! You recover their contract, an artifact, and 2,000 Gold."),
                                new H4ActGiveArtifact(PickSafeArtifactId(2, 3)),
                                new H4ActGiveMaterial(Gold: 2000),
                                new H4ActIncExp(2000),
                                new H4ActRemEvent()
                            ]),
                            LossAction: new H4ActNoOp())
                    ])
                },
                _ => new H4PlacedEvent
                {
                    Name = evName,
                    Message = ru
                        ? "Праздничная ярмарка на тракте! Барды и торговцы чествуют вашу армию: +3 к морали, +3 к удаче и +2500 опыта!"
                        : "A roadside Festival of Fortune! Bards and merchants cheer your army: +3 Morale, +3 Luck, and +2,500 XP!",
                    Script = new H4ActSeq([new H4ActIncMorale(3), new H4ActIncLuck(3), new H4ActIncExp(2500), new H4ActRemEvent()])
                }
            };

            map.PlacedEvents.Add(pe);
            map.Objects.Add(new H4EventTriggerObject { X = tx, Y = ty, Z = 0, EventName = evName });
            triggerSpots.Add((tx, ty));
            roadPlaced++;
        }

        // === 3b. SEER'S HUT MINI-QUESTS (Alchemist's Exchange + Bounty Hunter's Contract!) ===
        int half = size / 2;
        bool placedAlchemist = !evOpts.EnableSeerMiniQuests, placedBounty = !evOpts.EnableSeerMiniQuests;
        for (int tries = 0; tries < 180 && (!placedAlchemist || !placedBounty); tries++)
        {
            int sx = rng.Next(14, size - 14);
            int sy = rng.Next(14, size - 14);
            if (!geom.IsInsideWithMargin(sx, sy, 8)) continue;
            if (occupied[sx, sy] || blocked[sx, sy] || roadMask[sx, sy] || isBorder[sx, sy]) continue;
            if (occupied[sx + 1, sy] || blocked[sx + 1, sy] || occupied[sx, sy + 1] || blocked[sx, sy + 1] || occupied[sx + 1, sy + 1] || blocked[sx + 1, sy + 1]) continue;
            var st = geom.GetTile(layer, sx, sy).Terrain;
            if (st is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
            if (townCenters.Any(tc => (tc.X - sx) * (tc.X - sx) + (tc.Y - sy) * (tc.Y - sy) < 225)) continue;

            if (!placedAlchemist)
            {
                ushort rewardArt = PickSafeArtifactId(3, 3);
                // Pick a distinct thematic Seer's Hut model (never Shop!) matching biome/role:
                var (aDef, aSubId, aSubName) = st switch
                {
                    H4Terrain.Snow or H4Terrain.Ice => ("Seer's hut.Igloo", (ushort)5, "igloo"),
                    H4Terrain.SwampDeep or H4Terrain.SwampShallow or H4Terrain.MagicGarden => ("Seer's hut.Mushroom", (ushort)10, "sub_mushroom"),
                    H4Terrain.GrassDry or H4Terrain.FieldOfLife => ("Seer's hut.Earthy", (ushort)2, "earthly"),
                    _ => rng.NextDouble() < 0.55
                        ? ("Seer's hut.Point of Power", (ushort)14, "point_of_power")
                        : ("Seer's hut.Earthy", (ushort)2, "earthly")
                };
                map.Objects.Add(new H4SeersHutObject
                {
                    X = sx, Y = sy, Z = 0,
                    DefName = aDef, SubTypeId = aSubId, SubTypeName = aSubName,
                    CustomName = ru ? "Хижина Алхимика" : "Alchemist's Hut",
                    QuestMessage = ru
                        ? "Принеси мне 10 серы — и я выменяю её на могущественный артефакт и щедро награжу опытом!"
                        : "Bring me 10 Sulfur — and I will trade it for a Major Artifact and generous experience!",
                    EncounteredAction = H4ScriptAction.EmptySeq,
                    QuestCondition = new H4CondMaterialsGte(4, 10, Target: 1), // 4 = Sulfur
                    CompletionAction = new H4ActSeq([
                        new H4ActTakeMaterial(Sulfur: 10, Target: 1),
                        new H4ActGiveArtifact(rewardArt, Target: 1),
                        new H4ActIncExp(2500, Target: 1),
                        new H4ActText(ru ? "Алхимик с восторгом забирает серу и вручает вам могущественный артефакт (+2500 опыта)!"
                                         : "The alchemist eagerly takes the Sulfur and hands you a Major Artifact (+2,500 XP)!")
                    ])
                });
                MarkRect(blocked, size, sx, sy, sx + 1, sy + 1);
                MarkRect(occupied, size, sx - 1, sy - 1, sx + 2, sy + 2);
                placedAlchemist = true;
            }
            else if (!placedBounty)
            {
                ushort rewardArt = PickSafeArtifactId(3, 4);
                string doneVar = "BountyContractDone";
                // Pick a distinct rustic lodge/house/mansion model (never Shop!):
                (string Def, ushort Id, string Sub)[] bountyModels =
                [
                    ("Seer's hut.House",              7,  "normal_house"),
                    ("Seer's hut.Farmhouse",          3,  "farmhouse"),
                    ("Seer's hut.Dillapidated House", 12, "dilapidated_house"),
                    ("Seer's hut.Mansion",            13, "mansion")
                ];
                var bMod = st is H4Terrain.Snow or H4Terrain.Ice
                    ? (Def: "Seer's hut.Igloo", Id: (ushort)5, Sub: "igloo")
                    : bountyModels[rng.Next(bountyModels.Length)];
                map.Objects.Add(new H4SeersHutObject
                {
                    X = sx, Y = sy, Z = 0,
                    DefName = bMod.Def, SubTypeId = bMod.Id, SubTypeName = bMod.Sub,
                    CustomName = ru ? "Охотник за головами" : "Bounty Hunter's Lodge",
                    QuestMessage = ru
                        ? "Контракт на опасных чудовищ: одолейте банду циклопов и огров-магов ради реликвии и 3000 золота!"
                        : "Monster bounty contract: defeat a gang of Cyclopes & Ogre Mages for a Relic and 3,000 Gold!",
                    EncounteredAction = new H4ActSeq([
                        new H4ActIf(
                            new H4CondVar(doneVar),
                            new H4ActText(ru ? "Охотник кивает вам: «Контракт уже выполнен, спасибо за помощь!»"
                                             : "The bounty hunter nods: 'Contract already completed, well fought!'"),
                            new H4ActAsk(
                                ru ? "Охотник за головами предлагает контракт: сразиться прямо сейчас с бандой (2 Циклопа и 8 Огров-магов) за редкий артефакт и 3000 золота?"
                                   : "Bounty Hunter's Contract: fight a dangerous gang (2 Cyclopes & 8 Ogre Mages) right now for a rare artifact and 3,000 Gold?",
                                YesAction: new H4ActCombat([(13, 2), (45, 8)],
                                    WinAction: new H4ActSeq([
                                        new H4ActSetBool(doneVar, true),
                                        new H4ActGiveArtifact(rewardArt, Target: 1),
                                        new H4ActGiveMaterial(Gold: 3000, Target: 1),
                                        new H4ActIncExp(3000, Target: 1),
                                        new H4ActText(ru ? "Контракт выполнен! Вы получаете редкий артефакт, 3000 золота и +3000 опыта!"
                                                         : "Contract complete! You claim a rare artifact, 3,000 Gold, and +3,000 XP!")
                                    ]),
                                    LossAction: new H4ActNoOp()),
                                NoAction: H4ScriptAction.EmptySeq))
                    ]),
                    QuestCondition = new H4CondFalse(),
                    CompletionAction = H4ScriptAction.EmptySeq
                });
                MarkRect(blocked, size, sx, sy, sx + 1, sy + 1);
                MarkRect(occupied, size, sx - 1, sy - 1, sx + 2, sy + 2);
                placedBounty = true;
            }
        }

        // === 3c. ORGANIC DEMOLITION SHORTCUTS (0..2 situational events per map, NEVER fake rock circles!) & WORLD COURIER ===
        if (evOpts.EnableCourierAndTimedPass)
        {
            PlaceOrganicDemolitionEvents(map, layer, geom, occupied, blocked, roadMask, isBorder, townCenters, placedMicroBiomes, triggerSpots, ref eventSeq, ru, rng);

            H4MapTimedEvent[] courierPool =
            [
                new()
                {
                    Name = "Merchant Caravan Surplus",
                    Message = ru
                        ? "Прибыл торговый караван! Налоговые сборы принесли в казну +1500 золота, +4 дерева и +4 руды."
                        : "A merchant caravan arrives! Tax surpluses bring +1,500 Gold, +4 Wood, and +4 Ore.",
                    FirstDay = (ushort)rng.Next(15, 24), RepeatInterval = 0, PlayerMask = 0x3F, HumanAiFlags = 0x01,
                    Gold = 1500, Wood = 4, Ore = 4
                },
                new()
                {
                    Name = "Alchemist Discovery",
                    Message = ru
                        ? "Учёные алхимики сообщают о прорыве: ваши лаборатории приносят +4 ртути, +4 серы, +4 кристалла и +4 самоцвета!"
                        : "Your alchemists report a breakthrough: your labs yield +4 Mercury, +4 Sulfur, +4 Crystal, and +4 Gems!",
                    FirstDay = (ushort)rng.Next(20, 30), RepeatInterval = 0, PlayerMask = 0x3F, HumanAiFlags = 0x01,
                    Mercury = 4, Sulfur = 4, Crystal = 4, Gems = 4
                },
                new()
                {
                    Name = "Treasury Audit Error",
                    Message = ru
                        ? "Прибыл гонец из столицы: из-за ошибки казначеев в учёте казна несёт убыток в 500 золота каждую неделю!"
                        : "A royal courier arrives: due to a treasury accounting error, your kingdom loses 500 Gold every week!",
                    FirstDay = (ushort)rng.Next(10, 16), RepeatInterval = 7, PlayerMask = 0x3F, HumanAiFlags = 0x01,
                    Gold = -500
                },
                new()
                {
                    Name = "Supply Wagon Ambush",
                    Message = ru
                        ? "Плохие вести от гонца: мародёры разграбили обоз снабжения (-750 золота, -3 дерева, -3 руды)."
                        : "Bad news from a courier: raiders plundered a supply convoy (-750 Gold, -3 Wood, -3 Ore).",
                    FirstDay = (ushort)rng.Next(12, 20), RepeatInterval = 0, PlayerMask = 0x3F, HumanAiFlags = 0x01,
                    Gold = -750, Wood = -3, Ore = -3
                }
            ];
            map.TimedEvents.Add(courierPool[rng.Next(courierPool.Length)]); // 1 concise courier event per map!
        }
    }

    /// <summary>
    /// Independent Month-2 Dynamic Victory Condition (Grail, Central Citadel, or Legendary Boss) —
    /// always honors opts.VictoryMode even when Random RPG Events are disabled!
    /// </summary>
    private void PopulateDynamicVictoryCondition(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom, RmgTemplate tpl,
        bool[,] occupied, bool[,] blocked, bool[,] roadMask, bool[,] isBorder,
        List<(int X, int Y)> townCenters, RmgGenerationOptions opts, Random rng)
    {
        if (opts.VictoryMode == DynamicVictoryMode.ClassicOnly)
            return;

        bool ru = opts.Language == H4Language.Russian;
        bool isEqui = opts.Profile == H4GameProfile.Equilibris351;
        int size = geom.Size;
        int half = size / 2;

        ushort PickSafeArtifactId(int minTier, int maxTier)
        {
            var pool = H4ArtifactCatalog.All
                .Where(a => (!a.IsEquilibrisOnly || isEqui) && a.Tier >= minTier && a.Tier <= maxTier && a.ArtifactId is not (124 or 166) && a.ArtifactId < 248 && (opts.AllowedArtifactIds == null || opts.AllowedArtifactIds.Contains(a.ArtifactId)))
                .ToList();
            if (pool.Count == 0) return 91; // Horseshoe fallback
            return pool[rng.Next(pool.Count)].ArtifactId;
        }

        bool guaranteedVc = opts.VictoryMode != DynamicVictoryMode.AutoSurprise;
        ushort vcDay = (ushort)(guaranteedVc ? rng.Next(28, 36) : rng.Next(28, 43));
        H4ScriptCondition vcTriggerCond = guaranteedVc
            ? new H4CondTrue()
            : new H4CondRandGt(0, 100, 72); // ~28% chance — genuine Month-2 surprise, not every game!

        // Find a neutral town closest to the map center for the "Conquer Central Citadel" victory quest
        H4MapObject? centralNeutralTown = map.Objects
            .Where(o => o.Z == 0 && ((o is H4TownObject t && t.Owner == H4PlayerColor.Neutral) || (o is H4RandomTownObject rt && rt.Owner == H4PlayerColor.Neutral)))
            .OrderBy(o => (o.X - half) * (o.X - half) + (o.Y - half) * (o.Y - half))
            .FirstOrDefault();

        int vcChoice = opts.VictoryMode switch
        {
            DynamicVictoryMode.AlwaysGrail   => 0,
            DynamicVictoryMode.AlwaysCitadel => centralNeutralTown != null ? 1 : 0,
            DynamicVictoryMode.AlwaysBoss    => 2,
            _ => rng.Next(centralNeutralTown != null ? 3 : 2) switch
            {
                0 => 0, // Grail
                1 => centralNeutralTown != null ? 1 : 2, // Citadel or Boss
                _ => 2  // Boss
            }
        };

        if (vcChoice == 2)
        {
            // Place a visible, named "Lair of the Dark Overlord" (Seer's Hut with Ask -> Boss Legion Combat) near the center!
            (int BX, int BY)? bossPos = null;
            for (int r = 2; r < size / 3 && bossPos == null; r += 2)
            {
                for (int tries = 0; tries < 24; tries++)
                {
                    int bx = Math.Clamp(half + rng.Next(-r, r + 1), 12, size - 14);
                    int by = Math.Clamp(half + rng.Next(-r, r + 1), 12, size - 14);
                    if (occupied[bx, by] || blocked[bx, by] || roadMask[bx, by] || isBorder[bx, by]) continue;
                    if (occupied[bx + 1, by] || blocked[bx + 1, by] || occupied[bx, by + 1] || blocked[bx, by + 1] || occupied[bx + 1, by + 1] || blocked[bx + 1, by + 1]) continue;
                    var bt = geom.GetTile(layer, bx, by).Terrain;
                    if (bt is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
                    bossPos = (bx, by);
                    break;
                }
            }

            if (bossPos is { } bp)
            {
                string bossName = ru ? "Логово Повелителя Тьмы" : "Lair of the Dark Overlord";
                ushort bossRelic = PickSafeArtifactId(4, 4);
                // Ominous Boss Lair models (Obsidian tower, Dark Cave, or Desolate sanctum — never Shop!):
                (string Def, ushort Id, string Sub)[] bossModels =
                [
                    ("Seer's hut.Obsidian", 8,  "obsidian"),
                    ("Seer's hut.Cave",     11, "cave"),
                    ("Seer's hut.Desolate", 1,  "desolation")
                ];
                var bossMod = bossModels[rng.Next(bossModels.Length)];
                map.Objects.Add(new H4SeersHutObject
                {
                    X = bp.BX, Y = bp.BY, Z = 0,
                    DefName = bossMod.Def, SubTypeId = bossMod.Id, SubTypeName = bossMod.Sub,
                    CustomName = bossName,
                    QuestMessage = ru
                        ? "Здесь укрылся Повелитель Тьмы и его гвардия (Чёрные драконы, Дьяволы и Вампиры). Бросьте ему вызов!"
                        : "The Dark Overlord and his elite legion (Black Dragons, Devils & Vampires) lurk here. Challenge him!",
                    EncounteredAction = new H4ActSeq([
                        new H4ActIf(
                            new H4CondVar("BossSlain"),
                            new H4ActText(ru ? "Логово пусто — Повелитель Тьмы уже повержен!" : "The lair lies silent — the Dark Overlord has already been slain!"),
                            new H4ActAsk(
                                ru ? $"{bossName}: вы готовы бросить вызов Легиону Босса (2 Чёрных дракона, 3 Дьявола, 8 Вампиров)?"
                                   : $"{bossName}: are you ready to challenge the Boss Legion (2 Black Dragons, 3 Devils, 8 Vampires)?",
                                YesAction: new H4ActCombat([(6, 2), (15, 3), (61, 8)],
                                    WinAction: new H4ActSeq([
                                        new H4ActSetBool("BossSlain", true),
                                        new H4ActGiveArtifact(bossRelic, Target: 1),
                                        new H4ActGiveMaterial(Gold: 5000, Target: 1),
                                        new H4ActText(ru ? "Повелитель Тьмы повержен! Вы забираете его реликвию и 5000 золота!"
                                                         : "The Dark Overlord is slain! You claim his Relic and 5,000 Gold!")
                                    ]),
                                    LossAction: new H4ActNoOp()),
                                NoAction: H4ScriptAction.EmptySeq))
                    ]),
                    QuestCondition = new H4CondFalse(),
                    CompletionAction = H4ScriptAction.EmptySeq
                });
                MarkRect(blocked, size, bp.BX, bp.BY, bp.BX + 1, bp.BY + 1);
                MarkRect(occupied, size, bp.BX - 1, bp.BY - 1, bp.BX + 2, bp.BY + 2);

                map.TimedEvents.Add(new H4MapTimedEvent
                {
                    Name = "WinConditionChanged",
                    Message = "",
                    FirstDay = vcDay,
                    RepeatInterval = 0,
                    PlayerMask = 0x3F,
                    HumanAiFlags = 0x01,
                    Script = new H4ActIf(
                        Condition: vcTriggerCond,
                        ThenAction: new H4ActSeq([
                            new H4ActSetVcText(ru
                                ? $"Вы можете победить, сокрушив Повелителя Тьмы в центре карты ({bossName})!"
                                : $"You can win by defeating the Dark Overlord in the map center ({bossName})!"),
                            new H4ActText(ru
                                ? $"Тёмное знамение! В самом сердце карты пробудился Повелитель Тьмы ({bossName}). Тот, кто первым одолеет его легион, немедленно одержит победу!"
                                : $"A dark omen! The Dark Overlord has awakened in the heart of the realm ({bossName}). Whoever slays his legion first claims instant victory!"),
                            new H4ActSetBool("BossWin", true)
                        ]),
                        ElseAction: H4ScriptAction.EmptySeq)
                });

                map.ContinuousEvents.Add(new H4MapContinuousEvent
                {
                    Name = "WinCheck",
                    Script = new H4ActSeq([
                        new H4ActIf(
                            Condition: new H4CondAnd(
                                new H4CondVar("BossSlain"),
                                new H4CondVar("BossWin")),
                            ThenAction: new H4ActSeq([
                                new H4ActText(ru
                                    ? "Повелитель Тьмы сокрушён! Слава победителю — Победа ваша!"
                                    : "The Dark Overlord has fallen! All hail the champion — Victory is yours!"),
                                new H4ActWin(Target: 1)
                            ]),
                            ElseAction: H4ScriptAction.EmptySeq)
                    ])
                });
                return;
            }
        }

        if (vcChoice == 1 && centralNeutralTown != null)
        {
            string citadelName = ru ? "Цитадель Вечности" : "Citadel of Eternity";
            if (centralNeutralTown is H4TownObject ct) ct.CustomName = citadelName;
            else if (centralNeutralTown is H4RandomTownObject crt) crt.CustomName = citadelName;

            map.TimedEvents.Add(new H4MapTimedEvent
            {
                Name = "WinConditionChanged",
                Message = "",
                FirstDay = vcDay,
                RepeatInterval = 0,
                PlayerMask = 0x3F,
                HumanAiFlags = 0x01,
                Script = new H4ActIf(
                    Condition: vcTriggerCond,
                    ThenAction: new H4ActSeq([
                        new H4ActSetVcText(ru
                            ? $"Вы можете победить, захватив и удержав {citadelName} в течение 7 дней!"
                            : $"You can win by capturing and holding {citadelName} for 7 days!"),
                        new H4ActText(ru
                            ? $"Королевский указ! В центре этих земель стоит легендарная {citadelName}. Тот, кто захватит и удержит её в течение 7 дней, будет провозглашён победителем!"
                            : $"Royal Proclamation! The legendary {citadelName} stands at the heart of these lands. Whoever captures and holds it for 7 full days claims victory!"),
                        new H4ActSetBool("CitadelWin", true)
                    ]),
                    ElseAction: H4ScriptAction.EmptySeq)
            });

            // Daily King-of-the-Hill check for ALL players (Human & AI):
            // - On capture (new owner): records holder + capture day and arms the global capture alert.
            // - After 7 full days held by the same owner: declares victory!
            map.TimedEvents.Add(new H4MapTimedEvent
            {
                Name = "CitadelHoldTracker",
                Message = "",
                FirstDay = 1,
                RepeatInterval = 1,
                PlayerMask = 0x3F,
                HumanAiFlags = 0x03, // Both Human and AI!
                Script = new H4ActIf(
                    Condition: new H4CondAnd(
                        new H4CondVar("CitadelWin"),
                        new H4CondOwnsTown(citadelName, Target: 1)),
                    ThenAction: new H4ActIf(
                        Condition: new H4CondAnd(
                            new H4CondVar("CitHeld"),
                            new H4CondPlayerEqVar("CitHolder")),
                        ThenAction: new H4ActIf(
                            Condition: new H4CondDayGteVarPlus("CitCapDay", 7),
                            ThenAction: new H4ActSeq([
                                new H4ActText(ru
                                    ? $"{citadelName} удерживалась 7 дней! Победа!"
                                    : $"{citadelName} has been held for 7 full days! Victory!"),
                                new H4ActWin(Target: 1)
                            ]),
                            ElseAction: H4ScriptAction.EmptySeq),
                        ElseAction: new H4ActSeq([
                            new H4ActSetBool("CitHeld", true),
                            new H4ActSetNumPlayer("CitHolder"),
                            new H4ActSetNumDay("CitCapDay"),
                            new H4ActSetBool("CitAlerted", false)
                        ])),
                    ElseAction: H4ScriptAction.EmptySeq)
            });

            // Daily Human-player alert: notifies humans immediately when ANY rival (AI or human) captures the Citadel
            // and gives them a 7-day countdown warning to recapture it!
            map.TimedEvents.Add(new H4MapTimedEvent
            {
                Name = "CitadelCaptureAlert",
                Message = "",
                FirstDay = 1,
                RepeatInterval = 1,
                PlayerMask = 0x3F,
                HumanAiFlags = 0x01, // Human players only
                Script = new H4ActIf(
                    Condition: new H4CondAnd(new H4CondVar("CitadelWin"), new H4CondVar("CitHeld")),
                    ThenAction: new H4ActIf(
                        Condition: new H4CondVar("CitAlerted"),
                        ThenAction: H4ScriptAction.EmptySeq,
                        ElseAction: new H4ActSeq([
                            new H4ActSetBool("CitAlerted", true),
                            new H4ActIf(
                                Condition: new H4CondOwnsTown(citadelName, Target: 1),
                                ThenAction: new H4ActText(ru
                                    ? $"Вы захватили {citadelName}! Удерживайте её 7 дней, чтобы одержать победу."
                                    : $"You have captured {citadelName}! Hold it for 7 full days to claim victory."),
                                ElseAction: new H4ActText(ru
                                    ? $"Тревога! Один из правителей захватил {citadelName}! У вас есть ровно 7 дней, чтобы отбить её — иначе соперник победит!"
                                    : $"Warning! A rival ruler has captured {citadelName}! You have 7 days to recapture it before they claim victory!"))
                        ])),
                    ElseAction: H4ScriptAction.EmptySeq)
            });
            return;
        }

        // Otherwise: Unearth the Ancient Grail!
        int existingGoldObelisks = map.Objects.OfType<H4AlignedObject>().Count(o => o.TypeName == "obelisk" && o.SubTypeName == "gold");
        int obelisksToAdd = Math.Max(0, 3 - existingGoldObelisks);
        for (int tries = 0; tries < 160 && obelisksToAdd > 0; tries++)
        {
            int ox = rng.Next(12, size - 12);
            int oy = rng.Next(12, size - 12);
            if (!geom.IsInsideWithMargin(ox, oy, 8) || occupied[ox, oy] || blocked[ox, oy] || roadMask[ox, oy] || isBorder[ox, oy]) continue;
            var ot = geom.GetTile(layer, ox, oy).Terrain;
            if (ot is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
            map.Objects.Add(H4ObjectCatalog.CreateObelisk(ox, oy, black: false));
            occupied[ox, oy] = true;
            blocked[ox, oy] = true;
            obelisksToAdd--;
        }

        bool buriedGrail = false;
        for (int tries = 0; tries < 160 && !buriedGrail; tries++)
        {
            int gx = rng.Next(14, size - 14);
            int gy = rng.Next(14, size - 14);
            if (!geom.IsInsideWithMargin(gx, gy, 8) || occupied[gx, gy] || blocked[gx, gy] || roadMask[gx, gy] || isBorder[gx, gy]) continue;
            var gt = geom.GetTile(layer, gx, gy).Terrain;
            if (gt is H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver) continue;
            if (townCenters.Any(tc => (tc.X - gx) * (tc.X - gx) + (tc.Y - gy) * (tc.Y - gy) < 169)) continue;
            map.Objects.Add(new H4ObeliskMarkerObject { X = gx, Y = gy, Z = 0, ColorId = 0, ColorName = "gold" });
            buriedGrail = true;
        }

        if (buriedGrail)
        {
            map.TimedEvents.Add(new H4MapTimedEvent
            {
                Name = "WinConditionChanged",
                Message = "",
                FirstDay = vcDay,
                RepeatInterval = 0,
                PlayerMask = 0x3F,
                HumanAiFlags = 0x01,
                Script = new H4ActIf(
                    Condition: vcTriggerCond,
                    ThenAction: new H4ActSeq([
                        new H4ActSetVcText(ru
                            ? "Вы можете победить, выкопав Грааль (по золотым обелискам) и доставив его в любой свой город!"
                            : "You can win by digging up the Grail (via Gold Obelisks) and bringing it into any town!"),
                        new H4ActText(ru
                            ? "Ходят слухи, что в этих землях сокрыт древний Грааль! Отыщите его с помощью золотых обелисков, выкопайте и доставьте в любой город для установки — и победа ваша."
                            : "Rumors say the ancient Grail is buried in these lands! Visit the Gold Obelisks, dig it up, and bring it into any town to install it for victory."),
                        new H4ActSetBool("GrailWin", true)
                    ]),
                    ElseAction: H4ScriptAction.EmptySeq)
            });

            // Attach Grail-installation EnteredEvent to EVERY town on the map (surface & underground)!
            // Digging up the Grail is not enough — the hero must safely deliver it into a town to install it and win!
            var grailInstallScript = new H4ActSeq([
                new H4ActIf(
                    Condition: new H4CondAnd(
                        new H4CondHasArtifact(231, Target: 0, Count: 1),
                        new H4CondVar("GrailWin")),
                    ThenAction: new H4ActSeq([
                        new H4ActRemArtifact(231, Target: 1),
                        new H4ActText(ru
                            ? "Вы доставили древний Грааль в город и установили его! Вся земля преклоняется перед вами — Победа!"
                            : "You have delivered the ancient Grail and installed it in the town! Victory is yours!"),
                        new H4ActWin(Target: 1)
                    ]),
                    ElseAction: H4ScriptAction.EmptySeq)
            ]);
            foreach (var obj in map.Objects)
            {
                if (obj is H4TownObject t) t.EnteredEvent = grailInstallScript;
                else if (obj is H4RandomTownObject rt) rt.EnteredEvent = grailInstallScript;
            }
        }
    }

    /// <summary>
    /// Organic, situational Demolition / Bomb Events (0..2 per map, NEVER fake standalone rock circles!):
    /// (A) Guarded / Keymaster-Gated Mini-Biome Backdoor (~65% chance when a qualifying walled mini-biome exists):
    ///     Dwarven Sappers outside the solid back wall offer to blast a secret entrance straight into the vault.
    /// (B) Genuine Blocked Pass / Obstacle Barrier (~50% chance ONLY if BFS confirms >=31-tile detour or full block
    ///     across 2..4 real generated mountains/rocks/trees — e.g. with high obstacle sliders!):
    ///     Opened by either a Timed Earthquake or Dwarven Sappers dialog.
    /// </summary>
    private static void PlaceOrganicDemolitionEvents(
        H4Map map, H4TerrainLayer layer, H4GridGeometry geom,
        bool[,] occupied, bool[,] blocked, bool[,] roadMask, bool[,] isBorder,
        List<(int X, int Y)> townCenters, List<PlacedMicroBiomeInfo> placedMicroBiomes,
        List<(int X, int Y)> triggerSpots, ref int eventSeq, bool ru, Random rng)
    {
        int size = geom.Size;
        var blastableCells = new HashSet<(int X, int Y)>();
        foreach (var o in map.Objects)
        {
            if (o.Z != 0 || o is not H4AlignedObject ao || ao.TypeName != "decorative") continue;
            if (ao.SubTypeName is "mountain" or "rock" or "tree" or "wall" or "ice" or "shrub")
                blastableCells.Add((ao.X, ao.Y));
        }
        if (blastableCells.Count == 0) return;

        bool IsDryWalkable(int x, int y)
        {
            if (!geom.IsInsideWithMargin(x, y, 5) || blocked[x, y]) return false;
            var t = geom.GetTile(layer, x, y).Terrain;
            return t is not (H4Terrain.WaterDeep or H4Terrain.WaterShallow or H4Terrain.WaterRiver);
        }

        int CountOpenNeighbors(int x, int y)
        {
            int c = 0;
            foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                if (IsDryWalkable(x + dx, y + dy)) c++;
            return c;
        }

        // Bounded BFS returning shortest dry-walkable step count <= maxSteps, or -1 if unreachable/longer detour
        int BoundedWalkDist(int sx, int sy, int tx, int ty, int maxSteps, Func<int, int, bool>? extraBlocked = null)
        {
            if (sx == tx && sy == ty) return 0;
            var dist = new Dictionary<(int, int), int>(256) { [(sx, sy)] = 0 };
            var q = new Queue<(int X, int Y)>();
            q.Enqueue((sx, sy));
            while (q.Count > 0)
            {
                var (x, y) = q.Dequeue();
                int d = dist[(x, y)];
                if (d >= maxSteps) continue;
                foreach (var (dx, dy) in H4GridGeometry.Dirs8)
                {
                    int nx = x + dx, ny = y + dy;
                    if (!IsDryWalkable(nx, ny)) continue;
                    if (extraBlocked != null && extraBlocked(nx, ny)) continue;
                    if (nx == tx && ny == ty) return d + 1;
                    if (!dist.ContainsKey((nx, ny)))
                    {
                        dist[(nx, ny)] = d + 1;
                        q.Enqueue((nx, ny));
                    }
                }
            }
            return -1;
        }

        int eventsPlaced = 0;
        var usedBombs = new HashSet<(int X, int Y)>();

        // === (A) MINI-BIOME BACKDOOR (~65% chance if a qualifying walled guarded/gated mini-biome exists) ===
        if (placedMicroBiomes.Count > 0 && rng.NextDouble() < 0.65)
        {
            (int Dx, int Dy)[] sectorDirs = [(0, 1), (1, 0), (0, -1), (-1, 0)];
            var candidates = placedMicroBiomes
                .Where(m => m.IsWalled && (m.HasGate || m.GuardValue >= 5000))
                .OrderByDescending(m => m.HasGate ? 1 : 0)
                .ThenBy(_ => rng.Next())
                .ToList();

            foreach (var mb in candidates)
            {
                var (fdx, fdy) = sectorDirs[mb.EntrySector];
                int[] trySectors = [(mb.EntrySector + 2) % 4, (mb.EntrySector + 1) % 4, (mb.EntrySector + 3) % 4];
                bool placedBackdoor = false;

                foreach (int trySec in trySectors)
                {
                    if (placedBackdoor) break;
                    var (dx, dy) = sectorDirs[trySec];
                    var (px, py) = (-dy, dx); // perpendicular axis for a clean 2-tile wide breach

                    foreach (int lane in new[] { 0, -1, 1 })
                    {
                        (int X, int Y)? insideTile = null;
                        (int X, int Y)? outsideTile = null;
                        var wallLine = new List<(int X, int Y)>();

                        int maxRay = mb.R + 10;
                        for (int d = 1; d <= maxRay; d++)
                        {
                            int rx = mb.X + dx * d + px * lane;
                            int ry = mb.Y + dy * d + py * lane;
                            if (!geom.IsInsideWithMargin(rx, ry, 5)) break;

                            if (wallLine.Count == 0)
                            {
                                if (IsDryWalkable(rx, ry))
                                    insideTile = (rx, ry);
                                else if (blocked[rx, ry] && blastableCells.Contains((rx, ry)))
                                    wallLine.Add((rx, ry));
                            }
                            else if (outsideTile == null)
                            {
                                if (blocked[rx, ry])
                                {
                                    wallLine.Add((rx, ry));
                                    if (wallLine.Count > 5) break;
                                }
                                else if (IsDryWalkable(rx, ry) && !roadMask[rx, ry])
                                {
                                    outsideTile = (rx, ry);
                                    break;
                                }
                                else break;
                            }
                        }

                        if (insideTile is not { } inP || outsideTile is not { } outP || wallLine.Count is < 1 or > 5)
                            continue;
                        if (CountOpenNeighbors(outP.X, outP.Y) < 3) continue;
                        if (townCenters.Any(tc => (tc.X - outP.X) * (tc.X - outP.X) + (tc.Y - outP.Y) * (tc.Y - outP.Y) < 100))
                            continue;

                        // Seal the mini-biome's front entrance (guarded by Front Guard / Border Gate) during BFS
                        // to verify the wall is 100% solid with ZERO accidental gaps!
                        bool IsFrontEntrance(int x, int y)
                        {
                            int relX = x - mb.X, relY = y - mb.Y;
                            int alongFront = relX * fdx + relY * fdy;
                            int perpFront = Math.Abs(relX * (-fdy) + relY * fdx);
                            return alongFront >= Math.Max(2, mb.R - 3) && alongFront <= (int)Math.Ceiling(mb.R * 1.6) + 3 && perpFront <= 4;
                        }
                        if (BoundedWalkDist(outP.X, outP.Y, inP.X, inP.Y, maxSteps: 26, extraBlocked: IsFrontEntrance) >= 0)
                            continue;

                        // Collect every real decorative obstacle along the breach (width +/-2 perpendicular to catch 2x2 mountain anchors!)
                        var breachSet = new HashSet<(int X, int Y)>();
                        foreach (var (wx, wy) in wallLine)
                        {
                            for (int dw = -1; dw <= 1; dw++)
                            for (int w = -1; w <= 1; w++)
                            {
                                int bx = wx + dx * dw + px * w, by = wy + dy * dw + py * w;
                                if (blastableCells.Contains((bx, by)))
                                    breachSet.Add((bx, by));
                            }
                        }
                        if (breachSet.Count < 1 || breachSet.Overlaps(usedBombs)) continue;

                        string evName = $"BackdoorSappers #{eventSeq++}";
                        string bombName = $"BackdoorBlast_{eventSeq}";
                        foreach (var (bx, by) in breachSet)
                        {
                            map.Objects.Add(new H4BombObject { X = bx, Y = by, Z = 0, BombName = bombName });
                            usedBombs.Add((bx, by));
                        }

                        int cost = mb.HasGate ? 2200 : 1600;
                        map.PlacedEvents.Add(new H4PlacedEvent
                        {
                            Name = evName,
                            Message = "",
                            Script = new H4ActSeq([
                                new H4ActAsk(
                                    ru ? $"Гномы-подрывники разведали чёрный ход в охраняемую область «{mb.Name}»! За {cost} золота они подорвут стену, чтобы вы смогли пробраться в обход стражи. Нанять их?"
                                       : $"Dwarven sappers found a weak spot in the wall of '{mb.Name}'! For {cost:N0} Gold they will blast a secret backdoor past the front guard. Hire them?",
                                    YesAction: new H4ActIf(
                                        new H4CondMaterialsGte(0, cost),
                                        new H4ActSeq([
                                            new H4ActTakeMaterial(Gold: cost),
                                            new H4ActDetonate(bombName),
                                            new H4ActText(ru
                                                ? "БАБАХ!! Заряды разнесли стену — открылся тайный чёрный ход прямо в сокровищницу!"
                                                : "KABOOM!! The charges shatter the wall — a secret backdoor into the vault is wide open!"),
                                            new H4ActRemEvent()
                                        ]),
                                        new H4ActText(ru
                                            ? $"Гномы качают головой: «Нужно {cost} золота, порох нынче дорог!»"
                                            : $"The dwarves shake their heads: 'We need {cost:N0} Gold — blasting powder isn't cheap!'")),
                                    NoAction: new H4ActNoOp())
                            ])
                        });
                        map.Objects.Add(new H4EventTriggerObject { X = outP.X, Y = outP.Y, Z = 0, EventName = evName });
                        occupied[outP.X, outP.Y] = true;
                        triggerSpots.Add(outP);
                        eventsPlaced++;
                        placedBackdoor = true;
                        break;
                    }
                }
                if (placedBackdoor) break;
            }
        }

        // === (B) REAL BLOCKED-PASS / OBSTACLE BARRIER SHORTCUT (~50% chance ONLY if BFS finds a true >=21-step barrier!) ===
        if (eventsPlaced < 2 && rng.NextDouble() < 0.50)
        {
            var probePool = blastableCells
                .Where(p => geom.IsInsideWithMargin(p.X, p.Y, 9)
                         && !usedBombs.Contains(p)
                         && !townCenters.Any(tc => (tc.X - p.X) * (tc.X - p.X) + (tc.Y - p.Y) * (tc.Y - p.Y) < 196))
                .OrderByDescending(p => isBorder[p.X, p.Y] ? 1 : 0)
                .ThenBy(_ => rng.Next())
                .Take(220)
                .ToList();

            (int Dx, int Dy)[] axes = [(1, 0), (0, 1), (1, 1), (1, -1)];
            foreach (var anchor in probePool)
            {
                bool foundPass = false;
                foreach (var (dx, dy) in axes)
                {
                    var (px, py) = (-dy, dx);
                    // Walk backwards to find dry walkable side A
                    (int X, int Y)? sideA = null;
                    for (int s = 1; s <= 5; s++)
                    {
                        int ax = anchor.X - dx * s, ay = anchor.Y - dy * s;
                        if (IsDryWalkable(ax, ay)) { sideA = (ax, ay); break; }
                        if (!geom.IsInside(ax, ay) || !blocked[ax, ay]) break;
                    }
                    // Walk forwards to find dry walkable side B
                    (int X, int Y)? sideB = null;
                    for (int s = 1; s <= 5; s++)
                    {
                        int bx = anchor.X + dx * s, by = anchor.Y + dy * s;
                        if (IsDryWalkable(bx, by)) { sideB = (bx, by); break; }
                        if (!geom.IsInside(bx, by) || !blocked[bx, by]) break;
                    }
                    if (sideA is not { } a || sideB is not { } b) continue;

                    int stepsBetween = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y)) - 1;
                    if (stepsBetween is < 1 or > 5) continue;
                    if (CountOpenNeighbors(a.X, a.Y) < 4 || CountOpenNeighbors(b.X, b.Y) < 4) continue;

                    // Collect all blastable obstacles inside the barrier footprint (including +/-2 around centerline for 2x2 mountain anchors)
                    var breachSet = new HashSet<(int X, int Y)>();
                    for (int s = 0; s <= stepsBetween + 1; s++)
                    {
                        int wx = a.X + dx * s, wy = a.Y + dy * s;
                        for (int oy = -2; oy <= 2; oy++)
                        for (int ox = -2; ox <= 2; ox++)
                        {
                            int nwx = wx + ox, nwy = wy + oy;
                            if (blastableCells.Contains((nwx, nwy)))
                                breachSet.Add((nwx, nwy));
                        }
                    }
                    if (breachSet.Count < 1 || breachSet.Overlaps(usedBombs)) continue;

                    // CRITICAL CHECK: confirm A and B are truly blocked from each other (detour >= 21 steps or unreachable!)
                    if (BoundedWalkDist(a.X, a.Y, b.X, b.Y, maxSteps: 20) >= 0) continue;

                    string bombName = $"BlockedPassBlast_{eventSeq++}";
                    foreach (var (bx, by) in breachSet)
                    {
                        map.Objects.Add(new H4BombObject { X = bx, Y = by, Z = 0, BombName = bombName });
                        usedBombs.Add((bx, by));
                    }

                    bool useQuake = rng.NextDouble() < 0.50 || roadMask[a.X, a.Y];
                    if (useQuake)
                    {
                        map.TimedEvents.Add(new H4MapTimedEvent
                        {
                            Name = $"NaturalPassOpened_{eventSeq}",
                            Message = "",
                            FirstDay = (ushort)rng.Next(18, 26),
                            RepeatInterval = 0,
                            PlayerMask = 0x3F,
                            HumanAiFlags = 0x01,
                            Script = new H4ActSeq([
                                new H4ActDetonate(bombName),
                                new H4ActText(ru
                                    ? "Землетрясение сотрясло окрестности! Естественный завал обрушился, открыв новый короткий проход между областями!"
                                    : "An earthquake shakes the realm! A natural barrier collapses, opening a brand-new shortcut pass between regions!")
                            ])
                        });
                    }
                    else
                    {
                        string evName = $"PassSappers #{eventSeq++}";
                        map.PlacedEvents.Add(new H4PlacedEvent
                        {
                            Name = evName,
                            Message = "",
                            Script = new H4ActSeq([
                                new H4ActAsk(
                                    ru ? "Проход наглухо перекрыт завалом, но гномы-сапёры готовы расчистить здесь короткий путь за 1500 золота. Оплатить взрывные работы?"
                                       : "The pass ahead is completely blocked, but dwarven sappers offer to blast a shortcut through the barrier for 1,500 Gold. Pay them?",
                                    YesAction: new H4ActIf(
                                        new H4CondMaterialsGte(0, 1500),
                                        new H4ActSeq([
                                            new H4ActTakeMaterial(Gold: 1500),
                                            new H4ActDetonate(bombName),
                                            new H4ActText(ru
                                                ? "Заряды сработали чисто — завал расчищен, и перед вами открылся короткий путь!"
                                                : "Clean blast — the barrier crumbles and a direct shortcut opens before your army!"),
                                            new H4ActRemEvent()
                                        ]),
                                        new H4ActText(ru
                                            ? "Гномы хмурятся: «Без 1500 золота за дело не возьмёмся!»"
                                            : "The dwarves frown: 'No 1,500 Gold, no blasting!'")),
                                    NoAction: new H4ActNoOp())
                            ])
                        });
                        map.Objects.Add(new H4EventTriggerObject { X = a.X, Y = a.Y, Z = 0, EventName = evName });
                        occupied[a.X, a.Y] = true;
                        triggerSpots.Add(a);
                    }

                    eventsPlaced++;
                    foundPass = true;
                    break;
                }
                if (foundPass) break;
            }
        }
    }

    /// <summary>
    /// Living World Events ("Month / Week of ...") — 2..3 atmospheric realm-wide timed events on Month 2-3
    /// (human players only, HumanAiFlags = 0x01) with tangible resource/economy effects.
    /// </summary>
    private static void PopulateWorldWeekEvents(H4Map map, RmgGenerationOptions opts, Random rng)
    {
        bool ru = opts.Language == H4Language.Russian;
        (string Name, string MsgRu, string MsgEn, int Gold, int Wood, int Ore, int Merc, int Sulf, int Crys, int Gems)[] pool =
        [
            ("WorldWeek_GoldRush",
             "Неделя Золотой Лихорадки! Старатели открыли богатые жилы по всему королевству (+2500 золота).",
             "Week of the Gold Rush! Prospectors strike rich veins across the realm (+2,500 Gold).",
             2500, 0, 0, 0, 0, 0, 0),
            ("WorldWeek_RichHarvest",
             "Неделя Богатого Урожая! Лесопилки и рудники работают без перебоев (+8 дерева, +8 руды, +1000 золота).",
             "Week of the Rich Harvest! Lumber mills and quarries boom across the land (+8 Wood, +8 Ore, +1,000 Gold).",
             1000, 8, 8, 0, 0, 0, 0),
            ("WorldWeek_ArcaneSurge",
             "Неделя Алхимического Прилива! Магические потоки наполняют сокровищницы (+5 ртути, +5 серы, +5 кристаллов, +5 самоцветов).",
             "Week of Arcane Convergence! Leylines surge across the realm (+5 Mercury, +5 Sulfur, +5 Crystal, +5 Gems).",
             0, 0, 0, 5, 5, 5, 5),
            ("WorldWeek_GreatCaravan",
             "Месяц Великого Каравана! Заморские купцы щедро платят пошлины (+2000 золота, +4 кристалла, +4 самоцвета).",
             "Month of the Great Caravan! Distant merchants pay rich tariffs (+2,000 Gold, +4 Crystal, +4 Gems).",
             2000, 0, 0, 0, 0, 4, 4),
            ("WorldWeek_CrownTax",
             "Неделя Королевской Подати! Экстренные сборы на строительство укреплений (-1200 золота, но +7 дерева и +7 руды).",
             "Week of the Crown Tax! Emergency fortification levies (-1,200 Gold, but +7 Wood and +7 Ore).",
             -1200, 7, 7, 0, 0, 0, 0),
            ("WorldWeek_DarkEclipse",
             "Месяц Затмения! Тревожные знамения пугают купцов (-800 золота), но алхимики собирают редкую эссенцию (+6 серы, +6 ртути).",
             "Month of the Dark Eclipse! Omens rattle trade (-800 Gold), yet alchemists harvest rare essence (+6 Sulfur, +6 Mercury).",
             -800, 0, 0, 6, 6, 0, 0)
        ];

        var picked = pool.OrderBy(_ => rng.Next()).Take(3).ToList();
        ushort[] days = [(ushort)rng.Next(29, 34), (ushort)rng.Next(43, 50), (ushort)rng.Next(57, 65)];
        for (int i = 0; i < picked.Count; i++)
        {
            var e = picked[i];
            map.TimedEvents.Add(new H4MapTimedEvent
            {
                Name = e.Name,
                Message = ru ? e.MsgRu : e.MsgEn,
                FirstDay = days[i],
                RepeatInterval = 0,
                PlayerMask = 0x3F,
                HumanAiFlags = 0x01,
                Gold = e.Gold,
                Wood = e.Wood,
                Ore = e.Ore,
                Mercury = e.Merc,
                Sulfur = e.Sulf,
                Crystal = e.Crys,
                Gems = e.Gems
            });
        }
    }
}
