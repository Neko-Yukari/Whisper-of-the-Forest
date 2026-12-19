using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using Verse;
using WhisperOfTheForest.Equipment;
using WhisperOfTheForest.Missiles;
using WhisperOfTheForest.Spells;
using WhisperOfTheForest.Turrets;

namespace WhisperOfTheForest.Tests
{
    /// <summary>
    /// Offline contract &amp; seam tests for the v0.1.7 balance &amp; mechanic revision:
    /// Split multipliers, 5-glyph turret cap, stuffable ElvenLongbow + LivingWood trigger bonus,
    /// Railgun 1.0 AP + organ through-penetration, Bloodline 1..20 curves, tiered rituals, and
    /// Court caster AOE/control spell pool.
    /// </summary>
    internal static class BalanceRevisionTests
    {
        internal static IEnumerable<(string, Action)> All => new (string, Action)[]
        {
            ("balance: Split charges >M mana and <M time with ConfigErrors enforcement", SplitMultipliersAndValidation),
            ("balance: SpellTurret XML declares 5-glyph cap and CanCompileProjectile enforces it", TurretFiveGlyphCap),
            ("balance: ElvenLongbow XML is stuffable tier+1 bow and LivingWood boosts triggered spells", ElvenLongbowAndLivingWood),
            ("balance: Railgun XML uses 1.0 AP and selects vital internal organ + outer shell", RailgunOrganThroughPenetration),
            ("balance: ForestBloodlineGene XML curves progress strictly monotonically 1..20", BloodlineCurvesMonotonic),
            ("balance: RuneAwakening tiers and T3 MaterialTransmutation recipes match XML", RitualAndTransmutationRecipes),
            ("balance: Court caster AOE/control presets bypass colony unlock while player casts require it", CourtCasterPoolAndUnlockGate),
        };

        private static string FindRepoPath(string relativePath)
        {
            DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            throw new FileNotFoundException("Could not locate repo file: " + relativePath);
        }

        private static float ParseFloat(XElement parent, string name)
        {
            XElement el = parent.Element(name) ?? throw new InvalidOperationException("Missing element: " + name);
            return float.Parse(el.Value.Trim(), CultureInfo.InvariantCulture);
        }

        private static int ParseInt(XElement parent, string name)
        {
            XElement el = parent.Element(name) ?? throw new InvalidOperationException("Missing element: " + name);
            return int.Parse(el.Value.Trim(), CultureInfo.InvariantCulture);
        }

        private static SimpleCurve ParseCurve(XElement curveElement)
        {
            var curve = new SimpleCurve();
            foreach (XElement li in curveElement.Element("points")!.Elements("li"))
            {
                string raw = li.Value.Trim().Trim('(', ')');
                string[] parts = raw.Split(',');
                float x = float.Parse(parts[0].Trim(), CultureInfo.InvariantCulture);
                float y = float.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
                curve.Add(new CurvePoint(x, y));
            }

            return curve;
        }

        private static void EnsureXmlGlyphsRegistered()
        {
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Spells", "Spellbook.xml")));
            var effectTargets = new List<SpellTargetClass>
            {
                SpellTargetClass.Humanlike, SpellTargetClass.Animal, SpellTargetClass.Mechanoid, SpellTargetClass.Entity
            };

            foreach (XElement elem in doc.Root!.Elements())
            {
                string defName = elem.Element("defName")?.Value.Trim();
                if (string.IsNullOrEmpty(defName) || SpellDefs.Glyph(defName) != null)
                {
                    continue;
                }

                string kindRaw = elem.Element("kind")?.Value.Trim();
                if (!Enum.TryParse(kindRaw, out SpellGlyphKind kind))
                {
                    continue;
                }

                SpellGlyphDef def;
                switch (defName)
                {
                    case SpellDefs.EffectHarm:
                        def = new HarmGlyphDef { damage = ParseFloat(elem, "damage"), armorPenetration = ParseFloat(elem, "armorPenetration") };
                        break;
                    case SpellDefs.EffectFreeze:
                        def = new FreezeGlyphDef { freezeDurationTicks = ParseInt(elem, "freezeDurationTicks"), radius = ParseFloat(elem, "radius") };
                        break;
                    case SpellDefs.EffectColdSnap:
                        def = new ColdSnapGlyphDef { damage = ParseFloat(elem, "damage"), vulnerableFactor = ParseFloat(elem, "vulnerableFactor"), radius = ParseFloat(elem, "radius") };
                        break;
                    case SpellDefs.EffectSnare:
                        def = new SnareGlyphDef { rootDurationTicks = ParseInt(elem, "rootDurationTicks") };
                        break;
                    case SpellDefs.EffectHex:
                        def = new HexGlyphDef { hexDurationTicks = ParseInt(elem, "hexDurationTicks"), radius = ParseFloat(elem, "radius") };
                        break;
                    case SpellDefs.EffectExplosion:
                        def = new ExplosionGlyphDef { blastDamage = ParseFloat(elem, "blastDamage"), armorPenetration = ParseFloat(elem, "armorPenetration"), radius = ParseFloat(elem, "radius") };
                        break;
                    case SpellDefs.EffectLightning:
                        def = new LightningGlyphDef { burnDamage = ParseFloat(elem, "burnDamage"), armorPenetration = ParseFloat(elem, "armorPenetration"), empAmount = ParseFloat(elem, "empAmount") };
                        break;
                    default:
                        def = new SpellGlyphDef();
                        break;
                }

                def.defName = defName;
                def.kind = kind;
                def.requiresUnlock = bool.TryParse(elem.Element("requiresUnlock")?.Value.Trim(), out bool req) && req;
                def.manaCost = float.TryParse(elem.Element("manaCost")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float mc) ? mc : 0f;
                def.entropyCost = float.TryParse(elem.Element("entropyCost")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float ec) ? ec : 0f;
                def.experience = float.TryParse(elem.Element("experience")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float xp) ? xp : 0f;
                def.windupTicks = int.TryParse(elem.Element("windupTicks")?.Value.Trim(), out int wt) ? wt : 0;
                def.channelTicks = int.TryParse(elem.Element("channelTicks")?.Value.Trim(), out int ct) ? ct : 0;
                def.recoveryTicks = int.TryParse(elem.Element("recoveryTicks")?.Value.Trim(), out int rt) ? rt : 0;
                def.factor = float.TryParse(elem.Element("factor")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float fac) ? fac : 0f;
                def.radius = def.radius > 0f ? def.radius : (float.TryParse(elem.Element("radius")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float rad) ? rad : 0f);
                def.missiles = int.TryParse(elem.Element("missiles")?.Value.Trim(), out int mis) ? mis : 0;
                def.splitManaFactorPerExtra = float.TryParse(elem.Element("splitManaFactorPerExtra")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float sm) ? sm : 0f;
                def.splitTimeFactorPerExtra = float.TryParse(elem.Element("splitTimeFactorPerExtra")?.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float st) ? st : 0f;
                def.compatibleAugments = elem.Element("compatibleAugments")?.Elements("li").Select(x => x.Value.Trim()).ToList();
                def.excludesAugments = elem.Element("excludesAugments")?.Elements("li").Select(x => x.Value.Trim()).ToList();

                if (elem.Element("targets") != null)
                {
                    def.targets = elem.Element("targets")!.Elements("li")
                        .Select(x => (SpellTargetClass)Enum.Parse(typeof(SpellTargetClass), x.Value.Trim()))
                        .ToList();
                }
                else if (kind == SpellGlyphKind.Effect)
                {
                    def.targets = new List<SpellTargetClass>(effectTargets);
                }

                XElement projEl = elem.Element("projectile");
                if (projEl != null)
                {
                    def.projectile = new ArcaneMissileSettings
                    {
                        missileCount = ParseInt(projEl, "missileCount"),
                        speedCellsPerSecond = ParseFloat(projEl, "speedCellsPerSecond"),
                        maxRangeCells = ParseFloat(projEl, "maxRangeCells"),
                    };
                }

                XElement orbitEl = elem.Element("orbit");
                if (orbitEl != null)
                {
                    def.orbit = new SpellOrbitSpec
                    {
                        count = ParseInt(orbitEl, "count"),
                        distance = ParseFloat(orbitEl, "distance"),
                        angularSpeedDegrees = ParseFloat(orbitEl, "angularSpeedDegrees"),
                        hitRadius = ParseFloat(orbitEl, "hitRadius"),
                        lifetimeTicks = ParseInt(orbitEl, "lifetimeTicks"),
                    };
                }

                DefDatabase<SpellGlyphDef>.Add(def);
            }
        }

        private static void SplitMultipliersAndValidation()
        {
            EnsureXmlGlyphsRegistered();
            SpellTuningDef tuning = SpellDefs.Tuning;
            int prevMaxMissiles = tuning.maxMissiles;
            tuning.maxMissiles = 5;
            try
            {
                SpellGlyphDef splitDef = SpellDefs.Glyph(SpellDefs.AugmentSplit);
                Check.True(splitDef != null, "WotF_Augment_Split loaded from Spellbook.xml");
                Check.True(splitDef!.splitManaFactorPerExtra > 1f, "splitManaFactorPerExtra > 1");
                Check.True(splitDef.splitTimeFactorPerExtra > 0f && splitDef.splitTimeFactorPerExtra < 1f, "splitTimeFactorPerExtra in (0,1)");

                string[] baseSeq = { SpellDefs.FormProjectile, SpellDefs.EffectHarm };
                string[] split1Seq = { SpellDefs.FormProjectile, SpellDefs.AugmentSplit, SpellDefs.EffectHarm };
                string[] split2Seq = { SpellDefs.FormProjectile, SpellDefs.AugmentSplit, SpellDefs.AugmentSplit, SpellDefs.EffectHarm };

                SpellCost baseCost = SpellCost.Derive(baseSeq);
                SpellCost split1Cost = SpellCost.Derive(split1Seq);
                SpellCost split2Cost = SpellCost.Derive(split2Seq);

                SpellTiming baseTime = SpellTiming.Derive(baseSeq);
                SpellTiming split1Time = SpellTiming.Derive(split1Seq);
                SpellTiming split2Time = SpellTiming.Derive(split2Seq);

                int baseTotal = baseTime.windupTicks + baseTime.channelTicks + baseTime.recoveryTicks;
                int split1Total = split1Time.windupTicks + split1Time.channelTicks + split1Time.recoveryTicks;
                int split2Total = split2Time.windupTicks + split2Time.channelTicks + split2Time.recoveryTicks;

                Check.True(split1Cost.mana > baseCost.mana * 3f, $"1x Split mana ({split1Cost.mana}) must exceed 3x base ({baseCost.mana * 3f})");
                Check.True(split2Cost.mana > baseCost.mana * 5f, $"2x Split mana ({split2Cost.mana}) must exceed 5x base ({baseCost.mana * 5f})");
                Check.True(Math.Abs(split1Cost.experience - baseCost.experience * 3f) < 0.01f, "1x Split XP scales 3x");
                Check.True(split1Total > baseTotal && split1Total < baseTotal * 3, $"1x Split time ({split1Total}) strictly between 1x and 3x base ({baseTotal})");
                Check.True(split2Total > split1Total && split2Total < baseTotal * 5, $"2x Split time ({split2Total}) strictly between 1x Split and 5x base ({baseTotal * 5})");

                // Orbit 3 -> 5 orbs (5/3 = 1.667x): mana > 5/3 base, time < 5/3 base
                string[] orbitBase = { SpellDefs.FormOrbit, SpellDefs.EffectHarm };
                string[] orbitSplit = { SpellDefs.FormOrbit, SpellDefs.AugmentSplit, SpellDefs.EffectHarm };
                SpellCost orbitBaseCost = SpellCost.Derive(orbitBase);
                SpellCost orbitSplitCost = SpellCost.Derive(orbitSplit);
                SpellTiming orbitBaseTime = SpellTiming.Derive(orbitBase);
                SpellTiming orbitSplitTime = SpellTiming.Derive(orbitSplit);
                int orbitBaseTicks = orbitBaseTime.windupTicks + orbitBaseTime.channelTicks + orbitBaseTime.recoveryTicks;
                int orbitSplitTicks = orbitSplitTime.windupTicks + orbitSplitTime.channelTicks + orbitSplitTime.recoveryTicks;
                Check.True(orbitSplitCost.mana > orbitBaseCost.mana * (5f / 3f), "Orbit Split mana > 5/3 base");
                Check.True(orbitSplitTicks > orbitBaseTicks && orbitSplitTicks < orbitBaseTicks * (5f / 3f), "Orbit Split time < 5/3 base");

                // ConfigErrors rejects non-Split glyphs carrying split multipliers
                var invalidOther = new SpellGlyphDef
                {
                    defName = "T_BadSplitCarry",
                    kind = SpellGlyphKind.Augment,
                    iconPath = "Spellbook/Glyphs/WotF_Augment_Split",
                    splitManaFactorPerExtra = 1.1f
                };
                Check.True(invalidOther.ConfigErrors().Any(e => e.Contains("WotF_Augment_Split")),
                    "Non-split glyph carrying splitManaFactorPerExtra flagged by ConfigErrors");
            }
            finally
            {
                tuning.maxMissiles = prevMaxMissiles;
            }
        }

        private static void TurretFiveGlyphCap()
        {
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Buildings", "SpellTurret.xml")));
            XElement turret = doc.Root!.Elements("ThingDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_SpellTurret");
            XElement compEl = turret.Element("comps")!.Elements("li")
                .First(li => (string)li.Attribute("Class") == typeof(CompProperties_SpellTurret).FullName);
            int xmlMaxGlyphs = ParseInt(compEl, "maxGlyphs");
            Check.Equal(5, xmlMaxGlyphs, "WotF_SpellTurret maxGlyphs XML");

            SpellTuningDef tuning = SpellDefs.Tuning;
            int prevMax = tuning.maxGlyphs;
            tuning.maxGlyphs = 10;
            try
            {
                SpellRecipe five = Glyphs.Recipe(Glyphs.Projectile, Glyphs.Harm, Glyphs.Harm, Glyphs.Harm, Glyphs.Harm);
                SpellRecipe six = Glyphs.Recipe(Glyphs.Projectile, Glyphs.Harm, Glyphs.Harm, Glyphs.Harm, Glyphs.Harm, Glyphs.Harm);

                Check.True(CompSpellTurret.CanCompileProjectile(five, out string okReason, xmlMaxGlyphs),
                    "5-glyph projectile compiles for turret: " + okReason);
                Check.True(!CompSpellTurret.CanCompileProjectile(six, out string tooLongReason, xmlMaxGlyphs),
                    "6-glyph projectile rejected for turret");
                Check.Equal("WotF_Turret_TooManyGlyphs", tooLongReason, "6-glyph rejection reason key");
            }
            finally
            {
                tuning.maxGlyphs = prevMax;
            }
        }

        private static void ElvenLongbowAndLivingWood()
        {
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Equipment", "ElvenWeapons.xml")));
            XElement bow = doc.Root!.Elements("ThingDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_ElvenLongbow");
            XElement arrow = doc.Root!.Elements("ThingDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_Projectile_ElvenArrow");

            Check.Equal("elven longbow", bow.Element("label")!.Value.Trim(), "WotF_ElvenLongbow label");
            List<string> cats = bow.Element("stuffCategories")!.Elements("li").Select(x => x.Value.Trim()).ToList();
            Check.True(cats.Contains("Woody") && cats.Contains("Metallic"), "WotF_ElvenLongbow stuffCategories");
            Check.True(bow.Element("costList") == null, "WotF_ElvenLongbow no fixed costList");
            Check.Equal(60, ParseInt(bow, "costStuffCount"), "WotF_ElvenLongbow costStuffCount");

            XElement proj = arrow.Element("projectile")!;
            Check.True(ParseFloat(proj, "damageAmountBase") > 17f, "ElvenArrow damage beats GreatBow 17");
            Check.True(ParseFloat(proj, "armorPenetrationBase") > 0.15f, "ElvenArrow AP beats GreatBow 0.15");

            XElement enchantEl = bow.Element("comps")!.Elements("li")
                .First(li => (string)li.Attribute("Class") == typeof(CompProperties_EnchantedEquipment).FullName);
            Check.Equal(2, ParseInt(enchantEl, "mithrilSlots"), "WotF_ElvenLongbow mithrilSlots");
            float livingFactor = ParseFloat(enchantEl, "livingWoodSpellFactor");
            Check.True(livingFactor > 1f, "livingWoodSpellFactor > 1");

            var livingWood = new ThingDef { defName = "Test_LivingWood" };
            var steel = new ThingDef { defName = "Test_Steel" };
            var props = new CompProperties_EnchantedEquipment
            {
                slots = 1,
                mithrilSlots = 2,
                mithrilStuff = steel,
                mithrilCostFactor = 0.7f,
                livingWoodStuff = livingWood,
                livingWoodSpellFactor = livingFactor,
                triggerChance = 1f,
            };

            Check.True(CompEnchantedEquipment.BuildReactionModifiers(props, steel) == null, "non-LivingWood stuff gives no reaction modifier");
            SpellStaffModifiers mods = CompEnchantedEquipment.BuildReactionModifiers(props, livingWood);
            Check.True(mods != null && Math.Abs(mods!.damageFactor - livingFactor) < 0.001f, "LivingWood gives livingWoodSpellFactor damageFactor");

            SpellCastPlan plan = SpellCompiler.Compile(Glyphs.Recipe(Glyphs.Touch, Glyphs.Harm), out string reason, mods);
            Check.True(plan != null, "Touch+Harm compiles with reaction mods: " + reason);
            var harm = (HarmEffect)plan!.steps[0];
            float scaledDamage = (float)typeof(HarmEffect)
                .GetField("damage", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .GetValue(harm)!;
            Check.True(Math.Abs(scaledDamage - 1f * livingFactor) < 0.001f, "compiled reactive Harm scales by livingWoodSpellFactor");
        }

        private static void RailgunOrganThroughPenetration()
        {
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Spells", "Railgun.xml")));
            XElement rgDef = doc.Root!.Elements("WhisperOfTheForest.Spells.SpellGlyphDef")
                .First(e => e.Element("defName")?.Value.Trim() == SpellDefs.SuperRailgun);
            XElement rgSpec = rgDef.Element("railgun")!;
            Check.Equal(1.0f, ParseFloat(rgSpec, "armorPenetration"), "Railgun armorPenetration");
            Check.True(ParseFloat(rgSpec, "organDamageFactor") > 0f, "Railgun organDamageFactor");
            Check.True(ParseFloat(rgSpec, "throughOuterDamageFactor") > 0f, "Railgun throughOuterDamageFactor");
            List<string> tagNames = rgSpec.Element("organTags")!.Elements("li").Select(x => x.Value.Trim()).ToList();
            Check.True(tagNames.Count >= 5, "Railgun organTags populated");

            var heartTag = new BodyPartTagDef { defName = "T_RG_BloodPumpingSource" };
            var brainTag = new BodyPartTagDef { defName = "T_RG_ConsciousnessSource" };
            var cageTag = new BodyPartTagDef { defName = "T_RG_BreathingSourceCage" };

            var torsoDef = new BodyPartDef { defName = "T_RG_Torso", destroyableByDamage = false };
            var ribDef = new BodyPartDef { defName = "T_RG_Ribcage", destroyableByDamage = false, tags = new List<BodyPartTagDef> { cageTag } };
            var heartDef = new BodyPartDef { defName = "T_RG_Heart", destroyableByDamage = true, tags = new List<BodyPartTagDef> { heartTag } };
            var headDef = new BodyPartDef { defName = "T_RG_Head", destroyableByDamage = true };
            var skullDef = new BodyPartDef { defName = "T_RG_Skull", destroyableByDamage = false };
            var brainDef = new BodyPartDef { defName = "T_RG_Brain", destroyableByDamage = true, tags = new List<BodyPartTagDef> { brainTag } };

            var torso = new BodyPartRecord { def = torsoDef, depth = BodyPartDepth.Outside };
            var ribcage = new BodyPartRecord { def = ribDef, depth = BodyPartDepth.Inside, parent = torso };
            var heart = new BodyPartRecord { def = heartDef, depth = BodyPartDepth.Inside, parent = torso };
            var head = new BodyPartRecord { def = headDef, depth = BodyPartDepth.Outside, parent = torso };
            var skull = new BodyPartRecord { def = skullDef, depth = BodyPartDepth.Inside, parent = head };
            var brain = new BodyPartRecord { def = brainDef, depth = BodyPartDepth.Inside, parent = skull };

            var parts = new[] { torso, ribcage, heart, head, skull, brain };
            List<BodyPartRecord> organs = RailgunCastService.CollectCandidateOrgans(parts, new[] { heartTag, brainTag });
            Check.Equal(2, organs.Count, "collects only Heart and Brain as vital internal organs");
            Check.True(organs.Contains(heart) && organs.Contains(brain) && !organs.Contains(ribcage) && !organs.Contains(skull),
                "excludes bones and outer parts");
            Check.True(ReferenceEquals(torso, RailgunCastService.FindEnclosingOuterPart(heart)), "Heart enclosing outer part is Torso");
            Check.True(ReferenceEquals(head, RailgunCastService.FindEnclosingOuterPart(brain)), "Brain enclosing outer part is Head");
        }

        private static void BloodlineCurvesMonotonic()
        {
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Genes", "ForestBloodlineGene.xml")));
            XElement gene = doc.Root!.Element("WhisperOfTheForest.Race.WotF_ForestBloodlineGeneDef")!;
            Check.Equal(20, ParseInt(gene, "maxLevel"), "Bloodline maxLevel");

            AssertStrictlyIncreasing(ParseCurve(gene.Element("manaRegenCurve")!), 1, 20, "manaRegenCurve");
            AssertStrictlyIncreasing(ParseCurve(gene.Element("manaMaxCurve")!), 1, 20, "manaMaxCurve");
            AssertStrictlyIncreasing(ParseCurve(gene.Element("entropyMaxCurve")!), 1, 20, "entropyMaxCurve");
            AssertStrictlyIncreasing(ParseCurve(gene.Element("entropyRecoveryFactorCurve")!), 1, 20, "entropyRecoveryFactorCurve");
            AssertStrictlyIncreasing(ParseCurve(gene.Element("xpToNextLevelCurve")!), 1, 19, "xpToNextLevelCurve");
        }

        private static void AssertStrictlyIncreasing(SimpleCurve curve, int minLevel, int maxLevel, string name)
        {
            float prev = curve.Evaluate(minLevel);
            for (int lv = minLevel + 1; lv <= maxLevel; lv++)
            {
                float cur = curve.Evaluate(lv);
                Check.True(cur > prev, $"{name} must strictly increase at Lv.{lv} ({prev} -> {cur})");
                prev = cur;
            }
        }

        private static void RitualAndTransmutationRecipes()
        {
            XDocument ritualsDoc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Rituals", "Rituals.xml")));
            XElement runeAwakening = ritualsDoc.Root!.Elements("WhisperOfTheForest.Rituals.RitualDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_Ritual_RuneAwakening");
            List<XElement> tiers = runeAwakening.Element("runeTiers")!.Elements("li").OrderBy(x => ParseInt(x, "tier")).ToList();
            Check.Equal(3, tiers.Count, "RuneAwakening tier count");
            Check.True(ParseFloat(tiers[0], "manaCost") < ParseFloat(tiers[1], "manaCost")
                && ParseFloat(tiers[1], "manaCost") < ParseFloat(tiers[2], "manaCost"), "RuneAwakening manaCost T1 < T2 < T3");
            Check.True(ParseInt(tiers[0], "workAmount") < ParseInt(tiers[1], "workAmount")
                && ParseInt(tiers[1], "workAmount") < ParseInt(tiers[2], "workAmount"), "RuneAwakening workAmount T1 < T2 < T3");

            XDocument transDoc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Rituals", "MaterialTransmutation.xml")));
            XElement adam = transDoc.Root!.Elements("WhisperOfTheForest.Rituals.RitualDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_Ritual_TransmuteAdamantine");
            XElement mith = transDoc.Root!.Elements("WhisperOfTheForest.Rituals.RitualDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_Ritual_TransmuteMithril");

            Check.Equal(12, ParseInt(adam.Element("inputCosts")!, "WotF_ElvenSteel"), "Adamantine ElvenSteel input");
            Check.Equal(6, ParseInt(adam.Element("inputCosts")!, "Plasteel"), "Adamantine Plasteel input");
            Check.Equal(2, ParseInt(adam.Element("inputCosts")!, "Gold"), "Adamantine Gold input");
            Check.Equal(12, ParseInt(mith.Element("inputCosts")!, "WotF_ElvenSteel"), "Mithril ElvenSteel input");
            Check.Equal(20, ParseInt(mith.Element("inputCosts")!, "Silver"), "Mithril Silver input");
        }

        private static void CourtCasterPoolAndUnlockGate()
        {
            EnsureXmlGlyphsRegistered();
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Races", "GreenCourtPawns.xml")));
            XElement caster = doc.Root!.Elements("PawnKindDef")
                .First(e => e.Element("defName")?.Value.Trim() == "WotF_Elf_Caster");
            XElement extEl = caster.Element("modExtensions")!.Elements("li")
                .First(li => (string)li.Attribute("Class") == "WhisperOfTheForest.Court.CourtGearExtension");
            List<XElement> spellEls = extEl.Element("spells")!.Elements("li").ToList();
            Check.True(spellEls.Count >= 4, "WotF_Elf_Caster declares >= 4 spell presets");

            SpellTuningDef tuning = SpellDefs.Tuning;
            int prevMax = tuning.maxGlyphs;
            tuning.maxGlyphs = 10;
            try
            {
                foreach (XElement spellEl in spellEls)
                {
                    string key = spellEl.Element("nameKey")!.Value.Trim();
                    List<string> glyphs = spellEl.Element("glyphs")!.Elements("li").Select(x => x.Value.Trim()).ToList();
                    Check.True(!string.IsNullOrEmpty(key) && glyphs.Count <= 4, $"{key} fits apprentice 4-glyph cap");

                    var recipe = new SpellRecipe { name = key, glyphs = glyphs };
                    Check.True(!SpellCompiler.TryValidate(recipe, out string lockedReason, requireColonyUnlock: true),
                        $"{key} stays blocked for player colony before runes unlock");
                    Check.True(lockedReason.Contains("WotF_Spells.Reason.GlyphLocked"), $"{key} locked reason");

                    SpellCastPlan npcPlan = Verb_CastSpellStaff.AutoAttackPlan(recipe, requireColonyUnlock: false);
                    Check.True(npcPlan != null && npcPlan.targets.Contains(SpellTargetClass.Humanlike),
                        $"{key} compiles for NPC staff auto-attack against Humanlike targets");
                }
            }
            finally
            {
                tuning.maxGlyphs = prevMax;
            }
        }
    }
}
