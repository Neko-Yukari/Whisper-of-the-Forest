using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using WhisperOfTheForest.Equipment;
using WhisperOfTheForest.Spells;

namespace WhisperOfTheForest.Tests
{
    internal static class SpellbookChainTests
    {
        internal static IEnumerable<(string Name, Action Run)> All
        {
            get
            {
                yield return ("spellbook-chain: empty chain matches null slot until drafted", EmptyAndDraftAgainstNullSlot);
                yield return ("spellbook-chain: name-only edit marks dirty without changing glyphs", NameEditVsGlyphChange);
                yield return ("spellbook-chain: loaded saved spell matches identically", LoadedRecipeMatchesSaved);
                yield return ("spellbook-compile: amplify stacks additively while dampen stays multiplicative", AdditiveAmplifyAndMultiplicativeDampen);
                yield return ("spellbook-compile: lightning XML removes damage ramp and defines 5 progressive charge debuff stages", LightningXmlAndChargeStagesContract);
            }
        }

        private static void EmptyAndDraftAgainstNullSlot()
        {
            var chain = new SpellbookChain();
            Check.True(chain.MatchesSaved(null), "empty chain matches null saved slot");
            Check.True(chain.GlyphsMatchSaved(null), "empty glyphs match null saved slot");

            chain.Add(SpellDefs.FormProjectile);
            chain.Add(SpellDefs.EffectHarm);
            Check.True(!chain.MatchesSaved(null), "draft glyphs must mark unsaved against null slot");
            Check.True(!chain.GlyphsMatchSaved(null), "draft glyphs must trigger temporary cast mode");
        }

        private static void NameEditVsGlyphChange()
        {
            var saved = new SpellRecipe
            {
                name = "Bolt",
                glyphs = new List<string> { SpellDefs.FormProjectile, SpellDefs.EffectHarm }
            };

            var chain = new SpellbookChain();
            chain.LoadFrom(saved);
            chain.name = "Bolt Mk2";

            Check.True(!chain.MatchesSaved(saved), "rename must mark draft dirty");
            Check.True(chain.GlyphsMatchSaved(saved), "rename alone keeps glyph sequence unchanged");

            chain.Add(SpellDefs.AugmentSplit);
            Check.True(!chain.GlyphsMatchSaved(saved), "adding augment changes glyph sequence");
        }

        private static void LoadedRecipeMatchesSaved()
        {
            var saved = new SpellRecipe
            {
                name = "Nova",
                glyphs = new List<string> { SpellDefs.FormSelf, SpellDefs.EffectExplosion }
            };

            var chain = new SpellbookChain();
            chain.LoadFrom(saved);

            Check.True(chain.MatchesSaved(saved), "freshly loaded chain matches saved recipe");
            Check.True(chain.GlyphsMatchSaved(saved), "freshly loaded glyphs match saved recipe");
        }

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

        private static float ReadPrivateFloat(object obj, string fieldName)
        {
            FieldInfo fi = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fi == null) throw new InvalidOperationException($"Missing field {fieldName} on {obj.GetType().Name}");
            return (float)fi.GetValue(obj);
        }

        private static int ReadPrivateInt(object obj, string fieldName)
        {
            FieldInfo fi = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (fi == null) throw new InvalidOperationException($"Missing field {fieldName} on {obj.GetType().Name}");
            return (int)fi.GetValue(obj);
        }

        private static void AdditiveAmplifyAndMultiplicativeDampen()
        {
            var amp = new SpellGlyphDef { defName = SpellDefs.AugmentAmplify, kind = SpellGlyphKind.Augment, factor = 1.5f, radius = 0.4f };
            var damp = new SpellGlyphDef { defName = SpellDefs.AugmentDampen, kind = SpellGlyphKind.Augment, factor = 0.6f };
            var breakArmor = new SpellGlyphDef { defName = SpellDefs.AugmentBreakArmor, kind = SpellGlyphKind.Augment, factor = 0.35f };
            var staff = new SpellStaffModifiers { damageFactor = 1.44f, durationFactor = 1f, rangeFactor = 1f, windupFactor = 1f, manaFactor = 0.66f };

            var harm = new HarmGlyphDef { defName = SpellDefs.EffectHarm, kind = SpellGlyphKind.Effect, damage = 10f, armorPenetration = 0.5f };
            var exp = new ExplosionGlyphDef { defName = SpellDefs.EffectExplosion, kind = SpellGlyphKind.Effect, blastDamage = 12f, radius = 1.9f, armorPenetration = 0.5f };
            var lightning = new LightningGlyphDef { defName = SpellDefs.EffectLightning, kind = SpellGlyphKind.Effect, burnDamage = 12f, empAmount = 16f, armorPenetration = 0.5f, extendBaseChargeDurationTicks = 600 };

            // Additive Amplify: 1x -> 1.5x, 2x -> 2.0x, 4x -> 3.0x (never 1.5^4 = 5.0625x)
            var h1 = harm.Compile(new[] { amp }, null);
            var h2 = harm.Compile(new[] { amp, amp }, null);
            var h4 = harm.Compile(new[] { amp, amp, amp, amp }, null);
            Check.True(Math.Abs(ReadPrivateFloat(h1, "damage") - 15f) < 0.001f, "1x Amplify damage");
            Check.True(Math.Abs(ReadPrivateFloat(h2, "damage") - 20f) < 0.001f, "2x Amplify additive damage");
            Check.True(Math.Abs(ReadPrivateFloat(h4, "damage") - 30f) < 0.001f, "4x Amplify additive damage");

            // Dampen stays multiplicative: 0.6 * 0.6 = 0.36x
            var hd2 = harm.Compile(new[] { damp, damp }, null);
            Check.True(Math.Abs(ReadPrivateFloat(hd2, "damage") - 3.6f) < 0.001f, "2x Dampen multiplicative damage");

            // Explosion keeps additive radius (+0.4 per Amplify) and scales additive damage by staff
            var e3 = exp.Compile(new[] { amp, amp, amp, breakArmor }, staff);
            float expectedExpDmg = 12f * 2.5f * 1.44f; // 43.2
            Check.True(Math.Abs(ReadPrivateFloat(e3, "blastDamage") - expectedExpDmg) < 0.01f, "3x Amplify + staff blastDamage");
            Check.True(Math.Abs(ReadPrivateFloat(e3, "blastRadius") - 3.1f) < 0.001f, "3x Amplify blastRadius (+1.2)");
            Check.True(Math.Abs(ReadPrivateFloat(e3, "armorPenetration") - 0.85f) < 0.001f, "BreakArmor AP");

            // Lightning additive burn + EMP scaling (EMP does not multiply by staff.damageFactor) + base charge duration
            var l3 = lightning.Compile(new[] { amp, amp, amp }, staff);
            Check.True(Math.Abs(ReadPrivateFloat(l3, "burnDamage") - (12f * 2.5f * 1.44f)) < 0.01f, "3x Amplify Lightning burnDamage");
            Check.True(Math.Abs(ReadPrivateFloat(l3, "empDamage") - 40f) < 0.01f, "3x Amplify Lightning empDamage");
            Check.Equal(600, ReadPrivateInt(l3, "chargeDurationTicks"), "default Lightning chargeDurationTicks");
        }

        private static float ParseElementFloat(XElement parent, string name) =>
            float.Parse(parent.Element(name)!.Value.Trim(), CultureInfo.InvariantCulture);

        private static void LightningXmlAndChargeStagesContract()
        {
            XDocument spellbookDoc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Spells", "Spellbook.xml")));
            XElement lightningXml = spellbookDoc.Root?
                .Elements()
                .FirstOrDefault(e => string.Equals(e.Element("defName")?.Value.Trim(), SpellDefs.EffectLightning, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("WotF_Effect_Lightning not found in Spellbook.xml");

            Check.True(Math.Abs(ParseElementFloat(lightningXml, "burnDamage") - 12f) < 0.001f, "Lightning burnDamage XML");
            Check.True(Math.Abs(ParseElementFloat(lightningXml, "empAmount") - 16f) < 0.001f, "Lightning empAmount XML");
            Check.True(lightningXml.Element("perStackFactor") == null, "perStackFactor must be removed from XML");

            XDocument effectsDoc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Spells", "SpellEffects.xml")));
            XElement chargeHediff = effectsDoc.Root?
                .Elements("HediffDef")
                .FirstOrDefault(e => string.Equals(e.Element("defName")?.Value.Trim(), SpellEffectDefs.HediffLightningCharge, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("WotF_Hediff_LightningCharge not found in SpellEffects.xml");

            Check.True(Math.Abs(ParseElementFloat(chargeHediff, "maxSeverity") - 5f) < 0.001f, "maxSeverity=5");
            XElement[] stages = chargeHediff.Element("stages")?.Elements("li").ToArray() ?? Array.Empty<XElement>();
            Check.Equal(5, stages.Length, "5 progressive stages on LightningCharge");
            Check.True(stages[0].Element("minSeverity") == null, "Stage 0 must omit minSeverity");
            Check.True(Math.Abs(ParseElementFloat(stages[4], "minSeverity") - 5f) < 0.001f, "Stage 4 minSeverity=5");

            float stage5Con = float.Parse(stages[4].Element("capMods")!.Elements("li").First(li => li.Element("capacity")?.Value.Trim() == "Consciousness").Element("postFactor")!.Value.Trim(), CultureInfo.InvariantCulture);
            float stage5Mov = float.Parse(stages[4].Element("capMods")!.Elements("li").First(li => li.Element("capacity")?.Value.Trim() == "Moving").Element("postFactor")!.Value.Trim(), CultureInfo.InvariantCulture);
            float stage5Man = float.Parse(stages[4].Element("capMods")!.Elements("li").First(li => li.Element("capacity")?.Value.Trim() == "Manipulation").Element("postFactor")!.Value.Trim(), CultureInfo.InvariantCulture);
            float stage5Aim = ParseElementFloat(stages[4].Element("statFactors")!, "AimingDelayFactor");
            float stage5Melee = ParseElementFloat(stages[4].Element("statFactors")!, "MeleeCooldownFactor");

            Check.True(Math.Abs(stage5Con - 0.75f) < 0.001f && stage5Con > 0.30f, "Stage 5 Consciousness stays above downing threshold");
            Check.True(Math.Abs(stage5Mov - 0.40f) < 0.001f && stage5Con * stage5Mov > 0.15f, "Stage 5 Moving stays above immobile threshold");
            Check.True(Math.Abs(stage5Man - 0.75f) < 0.001f, "Stage 5 Manipulation postFactor");
            Check.True(Math.Abs(stage5Aim - 1.45f) < 0.001f, "Stage 5 AimingDelayFactor");
            Check.True(Math.Abs(stage5Melee - 1.45f) < 0.001f, "Stage 5 MeleeCooldownFactor");

            var lightning = new LightningGlyphDef
            {
                defName = SpellDefs.EffectLightning,
                kind = SpellGlyphKind.Effect,
                burnDamage = 12f,
                empAmount = 16f,
                armorPenetration = 0.5f,
                extendBaseChargeDurationTicks = 600
            };
            var extend = new SpellGlyphDef { defName = SpellDefs.AugmentExtend, kind = SpellGlyphKind.Augment, factor = 2f };
            var staff = new SpellStaffModifiers { damageFactor = 1f, durationFactor = 1.2f, rangeFactor = 1f, windupFactor = 1f, manaFactor = 1f };
            var extended = lightning.Compile(new[] { extend }, staff);
            Check.Equal(1440, ReadPrivateInt(extended, "chargeDurationTicks"), "Extend x2 * staff durationFactor 1.2");
        }
    }
}
