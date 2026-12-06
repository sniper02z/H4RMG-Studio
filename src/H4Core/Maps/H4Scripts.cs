using System.Text.Json;
using H4Core.Data;

namespace H4Core.Maps;

/// <summary>
/// Map-level Timed Event (verified v29 binary format from Bandits of the Rifen Maze.h4c).
/// Supports recurring weekly/daily AI-only resource/script boosts (matching RMGScripts.c!).
/// </summary>
public sealed class H4MapTimedEvent
{
    public string Name { get; set; } = "AI Weekly Boost";
    public string Message { get; set; } = "";
    public ushort FirstDay { get; set; } = 1;
    public ushort RepeatInterval { get; set; } = 7; // 0 = once, 7 = weekly
    public byte PlayerMask { get; set; } = 0x3F;    // Bits 0..5 = Red, Blue, Green, Orange, Purple, Teal
    public byte HumanAiFlags { get; set; } = 0x02;  // 1 = Human, 2 = AI only, 3 = Human + AI

    public int Gold { get; set; }
    public int Wood { get; set; }
    public int Ore { get; set; }
    public int Crystal { get; set; }
    public int Sulfur { get; set; }
    public int Mercury { get; set; }
    public int Gems { get; set; }
    public H4ScriptAction? Script { get; set; } // Optional script (verified from winCondition.h4c!)
}

/// <summary>
/// Map-level Continuous Event (verified byte-for-byte from winCondition.h4c).
/// Evaluated continuously during gameplay (e.g. checking AND(has_artifact(Grail), var("GrailWin")) -> win).
/// </summary>
public sealed class H4MapContinuousEvent
{
    public string Name { get; set; } = "WinCheck";
    public H4ActSeq Script { get; set; } = H4ScriptAction.EmptySeq;
}

/// <summary>
/// Map-level Placed Event (verified byte-for-byte from v29 Three Queens.h4c & Dungeon Crawl.h4c).
/// Referenced by name from H4PandorasBoxObject ("Resources.Pandoras Box") or H4EventTriggerObject ("Editor.Event Trigger").
/// </summary>
public sealed class H4PlacedEvent
{
    public string Name { get; set; } = "Random Event";
    public string Message { get; set; } = "";
    public H4ActSeq Script { get; set; } = H4ScriptAction.EmptySeq;
    public int Gold { get; set; }
    public int Wood { get; set; }
    public int Ore { get; set; }
    public int Crystal { get; set; }
    public int Sulfur { get; set; }
    public int Mercury { get; set; }
    public int Gems { get; set; }
    public byte PlayerMask { get; set; } = 0x3F;
    public byte HumanAiFlags { get; set; } = 0x01; // 1=Human only (never trigger interactive quests/events for AI!), 2=AI, 3=Both
}

// =========================================================================
// HoMM 4 Script AST (verified byte-for-byte against Samples/trader.h4c & Three Queens.h4c!)
// =========================================================================

public abstract record H4ScriptCondition;
public sealed record H4CondFalse() : H4ScriptCondition;
public sealed record H4CondTrue() : H4ScriptCondition;
public sealed record H4CondHasArtifact(ushort ArtifactId, byte Target = 0, byte Count = 1) : H4ScriptCondition;
public sealed record H4CondAnd(H4ScriptCondition Left, H4ScriptCondition Right) : H4ScriptCondition;
public sealed record H4CondVar(string Name) : H4ScriptCondition;
public sealed record H4CondRandGt(int Min, int Max, int Threshold) : H4ScriptCondition;
public sealed record H4CondOwnsTown(string TownName, byte Target = 1) : H4ScriptCondition;
public sealed record H4CondMaterialsGte(byte MaterialId, int Amount, byte Target = 1) : H4ScriptCondition;
public sealed record H4CondPlayerEqVar(string VarName) : H4ScriptCondition;
public sealed record H4CondDayGteVarPlus(string VarName, int Days) : H4ScriptCondition;

public abstract record H4ScriptAction
{
    public static readonly H4ActSeq EmptySeq = new([]);
}

public sealed record H4ActNoOp() : H4ScriptAction;
public sealed record H4ActRemThis() : H4ScriptAction;
public sealed record H4ActRemEvent() : H4ScriptAction;
public sealed record H4ActDetonate(string BombName) : H4ScriptAction;
public sealed record H4ActText(string Message) : H4ScriptAction;
public sealed record H4ActSetVcText(string Text, byte Target = 1) : H4ScriptAction;
public sealed record H4ActSetBool(string Name, bool Value) : H4ScriptAction;
public sealed record H4ActSetNumDay(string Name) : H4ScriptAction;
public sealed record H4ActSetNumPlayer(string Name) : H4ScriptAction;
public sealed record H4ActWin(byte Target = 1) : H4ScriptAction;
public sealed record H4ActSeq(List<H4ScriptAction> Actions) : H4ScriptAction;
public sealed record H4ActIf(H4ScriptCondition Condition, H4ScriptAction ThenAction, H4ScriptAction ElseAction) : H4ScriptAction;
public sealed record H4ActAsk(string Question, H4ScriptAction YesAction, H4ScriptAction NoAction) : H4ScriptAction;
public sealed record H4ActGiveArtifact(ushort ArtifactId, byte Target = 1) : H4ScriptAction;
public sealed record H4ActRemArtifact(ushort ArtifactId, byte Target = 1) : H4ScriptAction;
public sealed record H4ActGiveCreature(ushort CreatureId, ushort Count, byte Target = 1) : H4ScriptAction;
public sealed record H4ActIncLevel(byte Levels = 1, byte Target = 1) : H4ScriptAction;
public sealed record H4ActIncDamage(ushort Amount, byte Target = 1, byte IsPermanent = 1) : H4ScriptAction;
public sealed record H4ActIncMaxHp(ushort Amount, byte Target = 1, byte IsPermanent = 1) : H4ScriptAction;
public sealed record H4ActIncLuck(sbyte Amount, byte Target = 1) : H4ScriptAction;
public sealed record H4ActIncMorale(sbyte Amount, byte Target = 1) : H4ScriptAction;
public sealed record H4ActIncExp(int Amount, byte Target = 1) : H4ScriptAction;
public sealed record H4ActCombat(
    List<(ushort CreatureId, ushort Count)> Stacks,
    H4ScriptAction WinAction,
    H4ScriptAction? LossAction = null) : H4ScriptAction;
public sealed record H4ActGiveMaterial(
    int Gold = 0, int Wood = 0, int Ore = 0, int Crystal = 0, int Sulfur = 0, int Mercury = 0, int Gems = 0,
    byte Target = 1) : H4ScriptAction;
public sealed record H4ActTakeMaterial(
    int Gold = 0, int Wood = 0, int Ore = 0, int Crystal = 0, int Sulfur = 0, int Mercury = 0, int Gems = 0,
    byte Target = 1) : H4ScriptAction;

public static class H4ScriptWriter
{
    public static void WriteCondition(BinaryWriter bw, H4ScriptCondition cond, Action<BinaryWriter, string> writeStr)
    {
        switch (cond)
        {
            case H4CondFalse:
                writeStr(bw, "false");
                break;
            case H4CondTrue:
                writeStr(bw, "true");
                break;
            case H4CondHasArtifact ha:
                writeStr(bw, "has_artifact");
                bw.Write(ha.Target);
                bw.Write(ha.Count);
                bw.Write(ha.ArtifactId);
                break;
            case H4CondAnd and:
                writeStr(bw, "and");
                WriteCondition(bw, and.Left, writeStr);
                WriteCondition(bw, and.Right, writeStr);
                break;
            case H4CondVar v:
                writeStr(bw, "var");
                writeStr(bw, v.Name);
                break;
            case H4CondRandGt rgt:
                writeStr(bw, ">");
                writeStr(bw, "rand");
                bw.Write(rgt.Min);
                bw.Write(rgt.Max);
                writeStr(bw, "lit");
                bw.Write(rgt.Threshold);
                break;
            case H4CondOwnsTown ot:
                writeStr(bw, "owns_town");
                bw.Write(ot.Target);
                writeStr(bw, ot.TownName);
                break;
            case H4CondMaterialsGte mg:
                writeStr(bw, ">=");
                writeStr(bw, "materials");
                bw.Write(mg.Target);
                bw.Write(mg.MaterialId);
                writeStr(bw, "lit");
                bw.Write(mg.Amount);
                break;
            case H4CondPlayerEqVar pev:
                writeStr(bw, "==");
                writeStr(bw, "player");
                bw.Write((byte)1); // verified byte-for-byte from Beebee / Danger in the Trees / Unhappy Times!
                writeStr(bw, "var");
                writeStr(bw, pev.VarName);
                break;
            case H4CondDayGteVarPlus dgp:
                writeStr(bw, ">=");
                writeStr(bw, "day");
                writeStr(bw, "+");
                writeStr(bw, "var");
                writeStr(bw, dgp.VarName);
                writeStr(bw, "lit");
                bw.Write(dgp.Days);
                break;
            default:
                throw new NotSupportedException($"Unsupported condition: {cond.GetType().Name}");
        }
    }

    public static void WriteAction(BinaryWriter bw, H4ScriptAction action, Action<BinaryWriter, string> writeStr)
    {
        switch (action)
        {
            case H4ActNoOp:
                writeStr(bw, "no_op");
                break;
            case H4ActRemThis:
                writeStr(bw, "rem_this");
                break;
            case H4ActRemEvent:
                writeStr(bw, "rem_event");
                break;
            case H4ActDetonate det:
                writeStr(bw, "detonate");
                writeStr(bw, det.BombName);
                break;
            case H4ActText txt:
                writeStr(bw, "text");
                writeStr(bw, txt.Message);
                bw.Write((ushort)0); // verified trailing 00 00 from Dungeon Crawl.h4c!
                break;
            case H4ActSetVcText vc:
                writeStr(bw, "set_vc_text");
                bw.Write(vc.Target);
                writeStr(bw, vc.Text);
                break;
            case H4ActSetBool sb:
                writeStr(bw, "set_bool");
                writeStr(bw, sb.Name);
                writeStr(bw, sb.Value ? "true" : "false");
                break;
            case H4ActSetNumDay snd:
                writeStr(bw, "set_num");
                writeStr(bw, snd.Name);
                writeStr(bw, "day");
                break;
            case H4ActSetNumPlayer snp:
                writeStr(bw, "set_num");
                writeStr(bw, snp.Name);
                writeStr(bw, "player");
                bw.Write((byte)1); // verified byte-for-byte from official v29 maps!
                break;
            case H4ActWin w:
                writeStr(bw, "win");
                bw.Write(w.Target);
                break;
            case H4ActGiveCreature gc:
                writeStr(bw, "give_creature");
                bw.Write(gc.Target);
                bw.Write(gc.CreatureId);
                bw.Write(gc.Count);
                break;
            case H4ActIncLevel il:
                writeStr(bw, "inc_level");
                bw.Write(il.Target);
                bw.Write(il.Levels);
                break;
            case H4ActIncDamage idmg:
                writeStr(bw, "inc_damage");
                bw.Write(idmg.Target);
                bw.Write(idmg.Amount);
                bw.Write(idmg.IsPermanent);
                break;
            case H4ActIncMaxHp ihp:
                writeStr(bw, "inc_max_hp");
                bw.Write(ihp.Target);
                bw.Write(ihp.Amount);
                bw.Write(ihp.IsPermanent);
                break;
            case H4ActIncLuck iluck:
                writeStr(bw, "inc_luck");
                bw.Write(iluck.Target);
                bw.Write(iluck.Amount);
                break;
            case H4ActIncMorale imor:
                writeStr(bw, "inc_morale");
                bw.Write(imor.Target);
                bw.Write(imor.Amount);
                break;
            case H4ActIncExp iexp:
                writeStr(bw, "inc_exp");
                bw.Write(iexp.Target);
                bw.Write(iexp.Amount);
                break;
            case H4ActSeq seq:
                writeStr(bw, "seq");
                bw.Write((ushort)seq.Actions.Count);
                foreach (var child in seq.Actions)
                    WriteAction(bw, child, writeStr);
                break;
            case H4ActIf actIf:
                writeStr(bw, "if");
                WriteCondition(bw, actIf.Condition, writeStr);
                WriteAction(bw, actIf.ThenAction, writeStr);
                WriteAction(bw, actIf.ElseAction, writeStr);
                break;
            case H4ActAsk ask:
                writeStr(bw, "ask");
                writeStr(bw, ask.Question);
                WriteAction(bw, ask.YesAction, writeStr);
                WriteAction(bw, ask.NoAction, writeStr);
                break;
            case H4ActGiveArtifact ga:
                writeStr(bw, "give_artifact");
                bw.Write(ga.Target);
                bw.Write((ushort)1);
                bw.Write(ga.ArtifactId);
                break;
            case H4ActRemArtifact rem:
                writeStr(bw, "rem_artifact");
                bw.Write(rem.Target);
                bw.Write((ushort)1);
                bw.Write(rem.ArtifactId);
                break;
            case H4ActCombat cb:
                writeStr(bw, "combat");
                bw.Write((ushort)0);
                bw.Write((byte)0); // 3rd header byte verified byte-for-byte from Three Queens.h4c (00 00 00 before slot 0!)
                int sIdx = 0;
                for (int slot = 0; slot < 7; slot++)
                {
                    if (sIdx < cb.Stacks.Count)
                    {
                        var (cid, cnt) = cb.Stacks[sIdx++];
                        bw.Write((byte)0x00);
                        bw.Write((ushort)1);
                        bw.Write(cid);
                        bw.Write(cnt);
                        bw.Write((ushort)0);
                    }
                    else
                    {
                        bw.Write((byte)0xFF);
                    }
                }
                WriteAction(bw, cb.LossAction ?? new H4ActNoOp(), writeStr);
                WriteAction(bw, cb.WinAction, writeStr);
                break;
            case H4ActGiveMaterial gm:
                writeStr(bw, "give_material");
                bw.Write(gm.Target);
                bw.Write(gm.Gold);
                bw.Write(gm.Wood);
                bw.Write(gm.Ore);
                bw.Write(gm.Crystal);
                bw.Write(gm.Sulfur);
                bw.Write(gm.Mercury);
                bw.Write(gm.Gems);
                break;
            case H4ActTakeMaterial tm:
                writeStr(bw, "take_material");
                bw.Write(tm.Target);
                bw.Write(tm.Gold);
                bw.Write(tm.Wood);
                bw.Write(tm.Ore);
                bw.Write(tm.Crystal);
                bw.Write(tm.Sulfur);
                bw.Write(tm.Mercury);
                bw.Write(tm.Gems);
                break;
            default:
                throw new NotSupportedException($"Unsupported script action: {action.GetType().Name}");
        }
    }
}

/// <summary>
/// Editable Artifact Buyer Shop price configuration (loaded from templates/artifact_prices.json).
/// </summary>
public sealed class ArtifactPriceConfig
{
    public Dictionary<string, int> TierPrices { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Item"] = 100,
        ["Potion"] = 75,
        ["Wand"] = 300,
        ["Treasure"] = 300,
        ["Minor"] = 500,
        ["Major"] = 2000,
        ["Relic"] = 10000
    };

    public Dictionary<string, int> Overrides { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["grail"] = 0
    };

    public static ArtifactPriceConfig LoadOrDefault(string? path = null)
    {
        string? resolved = path;
        if (string.IsNullOrWhiteSpace(resolved) || !File.Exists(resolved))
        {
            string[] candidates =
            [
                Path.Combine(AppContext.BaseDirectory, "templates", "artifact_prices.json"),
                Path.Combine(Environment.CurrentDirectory, "templates", "artifact_prices.json"),
                @"d:\Downloads\h4project\templates\artifact_prices.json"
            ];
            resolved = candidates.FirstOrDefault(File.Exists);
        }

        if (resolved != null && File.Exists(resolved))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<ArtifactPriceConfig>(
                    File.ReadAllText(resolved),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip });
                if (loaded != null)
                {
                    loaded.TierPrices = new Dictionary<string, int>(loaded.TierPrices, StringComparer.OrdinalIgnoreCase);
                    loaded.Overrides = new Dictionary<string, int>(loaded.Overrides, StringComparer.OrdinalIgnoreCase);
                    return loaded;
                }
            }
            catch
            {
                // Fall back to safe defaults if user left a syntax typo in JSON
            }
        }
        return new ArtifactPriceConfig();
    }

    public int GetPrice(H4ArtifactDef art, bool isEquilibris)
    {
        // Only include verified binary artifact IDs (0..247), and strictly skip Parchment (0x7C=124) & Scroll (0xA6=166)
        // because HoMM 4 binary script streams expect an extra 2-byte spell ID immediately after 0x7C / 0xA6!
        if (art.Id >= 248 || art.Id is 124 or 166) return 0;

        string kw = art.Keyword.Trim();
        string name = art.Name.Trim();

        // Never buy Grail or unused/campaign placeholder slots
        if (kw.Equals("grail", StringComparison.OrdinalIgnoreCase)) return 0;
        if (kw.Equals("parchment", StringComparison.OrdinalIgnoreCase) || kw.Equals("scroll", StringComparison.OrdinalIgnoreCase)) return 0;
        if (!isEquilibris && (art.Id is 20 or 37 or 38)) return 0;
        if (kw.StartsWith("chapter_", StringComparison.OrdinalIgnoreCase) && !isEquilibris) return 0;
        if (kw.StartsWith("blank_", StringComparison.OrdinalIgnoreCase) && !isEquilibris) return 0;
        if (string.IsNullOrWhiteSpace(name) || name.StartsWith("Blank", StringComparison.OrdinalIgnoreCase)) return 0;

        // 1) Explicit per-artifact override by keyword or name
        if (Overrides.TryGetValue(kw, out int ov)) return Math.Max(0, ov);
        if (Overrides.TryGetValue(name, out int ovName)) return Math.Max(0, ovName);

        // 2) Special sub-categories: Wands & Potions
        if (kw.Contains("wand", StringComparison.OrdinalIgnoreCase) || name.Contains("Wand", StringComparison.OrdinalIgnoreCase))
            return TierPrices.TryGetValue("Wand", out int wp) ? wp : 300;
        if (kw.Contains("potion", StringComparison.OrdinalIgnoreCase) || name.Contains("Potion", StringComparison.OrdinalIgnoreCase)
            || kw.Contains("vial", StringComparison.OrdinalIgnoreCase) || kw.Contains("elixir", StringComparison.OrdinalIgnoreCase))
            return TierPrices.TryGetValue("Potion", out int pp) ? pp : 75;

        // 3) Tier-based price
        if (TierPrices.TryGetValue(art.Tier.Trim(), out int tp))
            return Math.Max(0, tp);

        return TierPrices.TryGetValue("Item", out int ip) ? ip : 100;
    }
}

/// <summary>
/// Builder for standard RMG map scripts (AI weekly boost + Artifact Buyer Quest Huts).
/// </summary>
public static class H4ScriptBuilder
{
    /// <summary>
    /// Adds balanced weekly AI-only boost Timed Events (from RMGScripts.c Script #6 + late-game scaling).
    /// Human players never receive these bonuses; avoids the old Equilibris infinite-movement bug!
    /// </summary>
    public static void AddAiWeeklyBoostEvents(H4Map map, byte aiPlayerMask = 0x3F, H4Language language = H4Language.English)
    {
        // Week 1-2 (Days 1..14): ZERO handouts so AI cannot rush Tier 4 dwellings in Week 1!
        // Starting Day 15 (Week 3): modest Gold/Wood/Ore upkeep (no rare resources yet).
        map.TimedEvents.Add(new H4MapTimedEvent
        {
            Name = H4Localization.AiWeeklyResourceEventName(language),
            Message = "",
            FirstDay = 15,
            RepeatInterval = 7,
            PlayerMask = aiPlayerMask,
            HumanAiFlags = 0x02, // AI ONLY
            Gold = 2500,
            Wood = 3,
            Ore = 3
        });

        // Starting Day 29 (Month 2): full mid/late-game resource scaling (+4000 Gold, +4 Wood/Ore, +2 Rare).
        map.TimedEvents.Add(new H4MapTimedEvent
        {
            Name = H4Localization.AiMonth2EscalationEventName(language),
            Message = "",
            FirstDay = 29,
            RepeatInterval = 7,
            PlayerMask = aiPlayerMask,
            HumanAiFlags = 0x02, // AI ONLY
            Gold = 4000,
            Wood = 4,
            Ore = 4,
            Crystal = 2,
            Sulfur = 2,
            Mercury = 2,
            Gems = 2
        });
    }

    /// <summary>
    /// Creates an unlimited-use Artifact Buyer Shop (Seer's hut.Shop) that:
    /// 1) First asks if the visiting army wants to sell ALL eligible artifacts at once, OR
    /// 2) Walks through each carried artifact with a Yes/No prompt showing its exact gold price.
    /// Prices are loaded from editable templates/artifact_prices.json!
    /// </summary>
    public static H4SeersHutObject BuildArtifactBuyerHut(
        int x, int y, int z,
        IReadOnlyList<H4ArtifactDef> artifacts,
        ArtifactPriceConfig prices,
        H4Language language,
        bool isEquilibris)
    {
        bool en = language == H4Language.English;
        var sellAllActions = new List<H4ScriptAction>();
        var sellOneByOneActions = new List<H4ScriptAction>();

        foreach (var art in artifacts)
        {
            int price = prices.GetPrice(art, isEquilibris);
            if (price <= 0) continue;

            var tradeSeq = new H4ActSeq([
                new H4ActRemArtifact(art.Id, Target: 1),
                new H4ActGiveMaterial(Gold: price, Target: 1)
            ]);

            // Bulk branch: automatically sells every eligible artifact carried by the army
            sellAllActions.Add(new H4ActIf(
                new H4CondHasArtifact(art.Id),
                tradeSeq,
                H4ScriptAction.EmptySeq));

            // Per-artifact branch: asks Yes/No with exact artifact name & gold price
            string q = en
                ? $"Do you want to sell {art.Name} for {price} gold?"
                : $"Продать артефакт \"{art.Name}\" за {price} золота?";

            sellOneByOneActions.Add(new H4ActIf(
                new H4CondHasArtifact(art.Id),
                new H4ActAsk(q, tradeSeq, H4ScriptAction.EmptySeq),
                H4ScriptAction.EmptySeq));
        }

        string greetQuestion = en
            ? "Welcome to the Artifact Buyer!\nDo you want to trade artifacts for gold?"
            : "Добро пожаловать в лавку скупщика!\nХотите поторговать артефактами за золото?";

        string modeQuestion = en
            ? "Do you want to sell ALL eligible artifacts in your army at once?\n\n(YES = Sell all at once; NO = Choose artifact by artifact)"
            : "Хотите продать ВСЕ подходящие артефакты в армии сразу?\n\n(ДА = продать всё скопом; НЕТ = выбирать по одному с указанием цены)";

        var rootSeq = new H4ActSeq([
            new H4ActAsk(
                greetQuestion,
                new H4ActAsk(
                    modeQuestion,
                    new H4ActSeq(sellAllActions),
                    new H4ActSeq(sellOneByOneActions)),
                H4ScriptAction.EmptySeq)
        ]);

        return new H4SeersHutObject
        {
            X = x,
            Y = y,
            Z = z,
            DefName = "Seer's hut.Shop",
            SubTypeId = 19,
            SubTypeName = "shop",
            CustomName = en ? "Artifact Buyer" : "Скупщик артефактов",
            QuestMessage = en
                ? "Bring me any unwanted artifacts and I will gladly buy them for gold!"
                : "Приноси ненужные артефакты — я с радостью выкуплю их за золото!",
            EncounteredAction = rootSeq,
            QuestCondition = new H4CondFalse(), // Never completes -> unlimited repeatable shop!
            CompletionAction = H4ScriptAction.EmptySeq
        };
    }
}
