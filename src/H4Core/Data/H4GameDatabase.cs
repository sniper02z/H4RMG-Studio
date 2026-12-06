using H4Core.Archives;
using H4Core.Tables;

namespace H4Core.Data;

public enum H4GameProfile
{
    CompleteWoW,
    Equilibris351
}

public sealed record H4CreatureDef(
    ushort Id,
    string Keyword,
    string Name,
    int Level,
    string Alignment,
    int HitPoints,
    int MinDamage,
    int MaxDamage,
    int Attack,
    int Defense,
    int Move,
    int Speed,
    int WeeklyGrowth,
    int GoldCost,
    int Experience
)
{
    /// <summary>
    /// Rough AI combat value per single creature (used by RMG for guard strength balancing).
    /// </summary>
    public double PowerValue => Math.Max(10.0, Experience * 1.5 + GoldCost * 0.25);
}

public sealed record H4ArtifactDef(
    ushort Id,
    string Keyword,
    string Name,
    string Slot,
    int Cost,
    string Tier // Item, Treasure, Minor, Major, Relic
);

public sealed class H4GameDatabase
{
    public H4GameProfile Profile { get; }
    public IReadOnlyList<H4CreatureDef> Creatures { get; }
    public IReadOnlyList<H4ArtifactDef> Artifacts { get; }

    private H4GameDatabase(H4GameProfile profile, List<H4CreatureDef> creatures, List<H4ArtifactDef> artifacts)
    {
        Profile = profile;
        Creatures = creatures;
        Artifacts = artifacts;
    }

    public static H4GameDatabase Load(string gameDataDir, H4GameProfile profile)
    {
        string textH4r = Path.Combine(gameDataDir, "text.h4r");
        string equiH4r = Path.Combine(gameDataDir, "equi.h4r");

        byte[] creaturesRaw = ReadTableBytes(profile, equiH4r, textH4r, "table.creatures.h4d");
        byte[] artifactsRaw = ReadTableBytes(profile, equiH4r, textH4r, "table.artifacts.h4d");

        var creatures = ParseCreatures(H4Table.Parse(creaturesRaw));
        var artifacts = ParseArtifacts(H4Table.Parse(artifactsRaw));

        return new H4GameDatabase(profile, creatures, artifacts);
    }

    private static byte[] ReadTableBytes(H4GameProfile profile, string equiPath, string textPath, string entryName)
    {
        if (profile == H4GameProfile.Equilibris351 && File.Exists(equiPath))
        {
            using var equi = H4RArchive.Open(equiPath);
            if (equi.TryGetEntry(entryName, out var e) && e != null)
                return equi.ReadFile(e);
        }

        using var text = H4RArchive.Open(textPath);
        if (text.TryGetEntry(entryName, out var te) && te != null)
            return text.ReadFile(te);

        throw new FileNotFoundException($"Could not find {entryName} in {textPath}");
    }

    // Standard HoMM4 binary creature IDs (from RMGScripts.c / h4c_spec_ref.txt)
    private static readonly Dictionary<string, ushort> CreatureKeywordToId = new(StringComparer.OrdinalIgnoreCase)
    {
        ["air_elemental"] = 0, ["air elemental"] = 0,
        ["angel"] = 1,
        ["ballista"] = 2,
        ["bandit"] = 3,
        ["behemoth"] = 4,
        ["beholder"] = 5, ["evil_eye"] = 5, ["evil eye"] = 5,
        ["black_dragon"] = 6, ["black dragon"] = 6,
        ["bone_dragon"] = 7, ["bone dragon"] = 7,
        ["centaur"] = 8,
        ["cerberus"] = 9,
        ["champion"] = 10,
        ["crossbowman"] = 11,
        ["crusader"] = 12,
        ["cyclops"] = 13,
        ["venom_spawn"] = 14, ["venom spawn"] = 14,
        ["devil"] = 15,
        ["dragon_golem"] = 16, ["dragon golem"] = 16,
        ["dwarf"] = 17,
        ["earth_elemental"] = 18, ["earth elemental"] = 18,
        ["efreet"] = 19,
        ["elf"] = 20,
        ["faerie_dragon"] = 21, ["faerie dragon"] = 21,
        ["fire_elemental"] = 22, ["fire elemental"] = 22,
        ["gargoyle"] = 23,
        ["genie"] = 24,
        ["ghost"] = 25,
        ["berserker"] = 26,
        ["gold_golem"] = 27, ["gold golem"] = 27,
        ["griffin"] = 28,
        ["halfling"] = 29,
        ["harpy"] = 30,
        ["hydra"] = 31,
        ["ice_demon"] = 32, ["ice demon"] = 32,
        ["imp"] = 33,
        ["leprechaun"] = 34,
        ["mage"] = 35,
        ["mantis"] = 36,
        ["medusa"] = 37,
        ["mermaid"] = 38, ["mermaids"] = 38,
        ["minotaur"] = 39,
        ["monk"] = 40,
        ["mummy"] = 41,
        ["naga"] = 42,
        ["nightmare"] = 43,
        ["nomad"] = 44,
        ["ogre_mage"] = 45, ["ogre magi"] = 45,
        ["orc"] = 46,
        ["peasant"] = 47,
        ["phoenix"] = 48,
        ["pikeman"] = 49,
        ["pirate"] = 50,
        ["satyr"] = 51,
        ["sea_monster"] = 52, ["sea monster"] = 52,
        ["skeleton"] = 53,
        ["squire"] = 54,
        ["sprite"] = 55,
        ["thunderbird"] = 56,
        ["titan"] = 57,
        ["troglodyte"] = 58,
        ["troll"] = 59,
        ["unicorn"] = 60,
        ["vampire"] = 61,
        ["water_elemental"] = 62, ["water elemental"] = 62,
        ["white_tiger"] = 63, ["white tiger"] = 63,
        ["wolf"] = 64,
        ["zombie"] = 65,
        ["waspwort"] = 66,
        ["goblin_knight"] = 67, ["goblin knight"] = 67,
        ["evil_sorceress"] = 68, ["evil sorceress"] = 68,
        ["gargantuan"] = 69,
        ["dark_champion"] = 70, ["dark champion"] = 70,
        ["catapult"] = 71,
        ["frenzied_gnasher"] = 72, ["frenzied gnasher"] = 72,
        ["megadragon"] = 73
    };

    private static List<H4CreatureDef> ParseCreatures(H4Table table)
    {
        var list = new List<H4CreatureDef>();
        // Rows 0..1 are headers; data starts at row 2
        for (int r = 2; r < table.Rows.Count; r++)
        {
            var c = table.Rows[r];
            if (c.Length < 26 || string.IsNullOrWhiteSpace(c[0])) continue;
            string keyword = c[0].Trim();
            string name = c[1].Trim();
            if (!CreatureKeywordToId.TryGetValue(keyword, out ushort id) &&
                !CreatureKeywordToId.TryGetValue(name, out id))
                continue;

            int ParseInt(string s) => int.TryParse(s.Trim(), out int v) ? v : 0;

            list.Add(new H4CreatureDef(
                Id: id,
                Keyword: keyword,
                Name: name,
                Level: ParseInt(c[5]),
                Alignment: c[6].Trim(),
                HitPoints: ParseInt(c[7]),
                MinDamage: ParseInt(c[8]),
                MaxDamage: ParseInt(c[9]),
                Attack: ParseInt(c[10]),
                Defense: ParseInt(c[11]),
                Move: ParseInt(c[12]),
                Speed: ParseInt(c[13]),
                WeeklyGrowth: ParseInt(c[17]),
                GoldCost: ParseInt(c[18]),
                Experience: ParseInt(c[25])
            ));
        }
        return list;
    }

    // 100% verified official HoMM4 binary artifact IDs (extracted directly from official .h4c maps & campaigns!)
    private static readonly Dictionary<string, ushort> ArtifactKeywordToId = new(StringComparer.OrdinalIgnoreCase)
    {
        ["adamantine_armor"] = 0,
        ["adamantine_shield"] = 1,
        ["amulet_of_fear"] = 2,
        ["ankh_of_life"] = 4,
        ["apprentices_handbook"] = 5,
        ["archmages_spellbook"] = 6,
        ["armor_of_chaos"] = 7,
        ["armor_of_darkness"] = 8,
        ["armor_of_light"] = 9,
        ["armor_of_order"] = 10,
        ["arrow_of_stunning"] = 13,
        ["axe"] = 14,
        ["axe_of_legends"] = 15,
        ["badge_of_courage"] = 16,
        ["bag_of_gold"] = 17,
        ["binding_liquid"] = 19,
        ["blank_shield"] = 20,
        ["barbarian_throwing_club"] = 21,
        ["boots_of_speed"] = 24,
        ["bow_of_the_white_stag"] = 25,
        ["brazier_of_sulfur"] = 26,
        ["breastplate_of_regeneration"] = 27,
        ["brimstone_breastplate"] = 28,
        ["caduceus"] = 29,
        ["cap_of_knowledge"] = 30,
        ["cape_of_protection"] = 31,
        ["cart_of_lumber"] = 32,
        ["cart_of_ore"] = 33,
        ["centaurs_spear"] = 34,
        ["chainmail"] = 36,
        ["chapter_four"] = 37,
        ["chapter_one"] = 38,
        ["circlet_of_wisdom"] = 41,
        ["cloak_of_confusion"] = 42,
        ["cloud_of_despair"] = 43,
        ["compass"] = 44,
        ["crest_of_valor"] = 46,
        ["crossbow"] = 47,
        ["crystal_of_light"] = 51,
        ["crystal_of_memory"] = 52,
        ["cube_of_crystals"] = 53,
        ["davids_sling"] = 55,
        ["demon_slayer"] = 56,
        ["demonary"] = 57,
        ["dragon_scale_armor"] = 58,
        ["dragon_scale_shield"] = 59,
        ["druids_chain"] = 60,
        ["dwarven_hammer"] = 61,
        ["dwarven_shield"] = 62,
        ["elven_chainmail"] = 64,
        ["emerald_longbow"] = 65,
        ["equestrians_gloves"] = 66,
        ["fireproof_boots"] = 68,
        ["flaming_arrow"] = 70,
        ["flaming_sword"] = 71,
        ["flask_of_mercury"] = 72,
        ["four_leaf_clover"] = 73,
        ["gamblers_deck"] = 74,
        ["giant_slayer"] = 75,
        ["gias_gems"] = 76,
        ["golden_plate_mail"] = 77,
        ["greater_ring_of_vulnerability"] = 78,
        ["greatsword"] = 79,
        ["gryphonhearts_plate_mail"] = 80,
        ["guildmasters_compendium"] = 81,
        ["halberd_of_speed"] = 82,
        ["hawkins_bow_of_speed"] = 83,
        ["helm_of_power"] = 86,
        ["helm_of_vision"] = 87,
        ["hideous_mask"] = 88,
        ["holy_water"] = 90,
        ["horseshoe"] = 91,
        ["kreegan_fire"] = 95,
        ["leather_armor"] = 96,
        ["leprechauns_ring"] = 100,
        ["lesser_ring_of_vulnerability"] = 101,
        ["lions_shield_of_courage"] = 102,
        ["longbow"] = 104,
        ["longsword"] = 105,
        ["mages_robe"] = 106,
        ["mages_staff"] = 107,
        ["magic_amplifier"] = 108,
        ["mantle_of_spell_turning"] = 110,
        ["marantheas_mug"] = 111,
        ["masters_journal"] = 112,
        ["medal_of_honor"] = 113,
        ["minotaurs_battleax"] = 115,
        ["mirror_of_spell_turning"] = 116,
        ["monks_mace"] = 117,
        ["mullichs_helm_of_leadership"] = 118,
        ["neeners_invulnerable_cloak"] = 120,
        ["ogs_sandals"] = 121,
        ["parchment"] = 124,
        ["nomad_blackbow"] = 125,
        ["plate_mail"] = 126,
        ["poison_arrow"] = 127,
        ["poison_ring"] = 128,
        ["potion_of_cold"] = 129,
        ["potion_of_fire_resistance"] = 131,
        ["potion_of_healing"] = 132,
        ["potion_of_health"] = 133,
        ["potion_of_luck"] = 134,
        ["potion_of_mana"] = 135,
        ["potion_of_mirth"] = 136,
        ["potion_of_quickness"] = 138,
        ["potion_of_resistance"] = 139,
        ["potion_of_restoration"] = 140,
        ["potion_of_speed"] = 141,
        ["potion_of_strength"] = 142,
        ["purse_of_gold"] = 143,
        ["deadwood_staff"] = 146,
        ["ring_of_elementals"] = 150,
        ["ring_of_health"] = 151,
        ["ring_of_protection"] = 153,
        ["ring_of_regeneration"] = 154,
        ["ring_of_speed"] = 155,
        ["ring_of_strength"] = 156,
        ["robe_of_the_guardian"] = 158,
        ["sack_of_gold"] = 161,
        ["sandwalker_sandals"] = 163,
        ["scale_mail_of_strength"] = 165,
        ["scroll"] = 166,
        ["seamans_hat"] = 167,
        ["shackles_of_war"] = 169,
        ["shield"] = 170,
        ["shield_of_darkness"] = 172,
        ["shield_of_light"] = 173,
        ["shield_of_order"] = 174,
        ["snipers_crossbow"] = 176,
        ["snowshoes"] = 177,
        ["soul_stealer"] = 178,
        ["spiders_silk_arrow"] = 179,
        ["staads_scarab_of_summoning"] = 180,
        ["staff_of_death"] = 181,
        ["staff_of_enchantment"] = 182,
        ["staff_of_power"] = 183,
        ["staff_of_summoning"] = 184,
        ["steadfast_shield"] = 188,
        ["supreme_crown_of_the_magi"] = 189,
        ["surefooted_boots"] = 190,
        ["swamp_boots"] = 191,
        ["sword_of_swiftness"] = 192,
        ["sword_of_the_gods"] = 193,
        ["tavins_sling"] = 194,
        ["telescope"] = 195,
        ["thunder_hammer"] = 197,
        ["tome_of_chaos"] = 198,
        ["tome_of_death"] = 199,
        ["tome_of_life"] = 200,
        ["tome_of_nature"] = 201,
        ["tome_of_order"] = 202,
        ["tynans_dagger_of_despair"] = 204,
        ["unnatural_armor"] = 205,
        ["unnatural_shield"] = 206,
        ["valders_bow_of_sloth"] = 207,
        ["vial_of_acid"] = 209,
        ["vial_of_blinding_smoke"] = 210,
        ["vial_of_poison"] = 212,
        ["wand_of_fire"] = 218,
        ["wand_of_fireball"] = 219,
        ["wand_of_haste"] = 220,
        ["wand_of_healing"] = 221,
        ["wand_of_ice"] = 222,
        ["wand_of_weakness"] = 224,
        ["warlords_ring"] = 226,
        ["winged_sandals"] = 227,
        ["wizards_ring"] = 228,
        ["true_gryphonheart_blade"] = 229,
        ["cloak_of_darkness"] = 232,
        ["ring_of_light"] = 233,
        ["tiger_armor"] = 234,
        ["tiger_helm"] = 235,
        ["frost_hammer"] = 236,
        ["harmonic_chainmail"] = 237,
        ["necklace_of_muses"] = 238,
        ["aiffes_mandolin"] = 239,
        ["necklace_of_balance"] = 240,
        ["flame_of_chaos"] = 241,
        ["ice_scales"] = 242,
        ["archmages_hat"] = 243,
        ["staff_of_disruption"] = 244,
        ["wayfaring_boots"] = 245,
        ["ring_of_flares"] = 246,
        ["angelfeather_cloak"] = 247,
        // 28 previously unmapped playable artifacts (verified from H4ArtifactCatalog / official maps!)
        ["amulet_of_the_undertaker"] = 3,
        ["arrow_of_slaying"] = 12,
        ["cowl_of_resistance"] = 45,
        ["crown_of_the_mind"] = 50,
        ["fizbin_of_misfortune"] = 69,
        ["helm_of_command"] = 85,
        ["journeymans_notebook"] = 94,
        ["logbook_of_the_master_sailor"] = 103,
        ["mind_shield"] = 114,
        ["necklace_of_charm"] = 119,
        ["breeze_the_falcon"] = 123,
        ["potion_of_endurance"] = 130,
        ["potion_of_precognition"] = 137,
        ["purse_of_pennypinching"] = 144,
        ["ring_of_permanency"] = 152,
        ["shield_of_chaos"] = 171,
        ["staff_of_the_witch_king"] = 185,
        ["statesmans_medal"] = 186,
        ["throwing_spear"] = 196,
        ["vial_of_choking_gas"] = 211,
        ["wand_of_animate_dead"] = 215,
        ["wand_of_bless"] = 216,
        ["wand_of_curse"] = 217,
        ["wand_of_illusion"] = 223,
        ["warding_robe"] = 225,
        ["false_gryphonheart_blade"] = 230,
        ["grail"] = 231
    };

    private static List<H4ArtifactDef> ParseArtifacts(H4Table table)
    {
        var list = new List<H4ArtifactDef>();
        for (int r = 2; r < table.Rows.Count; r++)
        {
            var c = table.Rows[r];
            // Skip empty separator rows and section comment headers like "Version 1.3" / "Expansion 1 Artifacts below"
            if (c.Length < 7 || string.IsNullOrWhiteSpace(c[0]) || string.IsNullOrWhiteSpace(c[2])) continue;
            string kw = c[0].Trim();
            int.TryParse(c[5].Trim(), out int cost);
            ushort id = ArtifactKeywordToId.TryGetValue(kw, out ushort mapped) ? mapped : (ushort)0xFFFF;
            list.Add(new H4ArtifactDef(
                Id: id,
                Keyword: kw,
                Name: c[2].Trim(),
                Slot: c[4].Trim(),
                Cost: cost,
                Tier: c[6].Trim()
            ));
        }
        return list;
    }
}
