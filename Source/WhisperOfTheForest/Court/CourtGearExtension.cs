using System.Collections.Generic;
using Verse;
using WhisperOfTheForest.Equipment;
using WhisperOfTheForest.Spells;

namespace WhisperOfTheForest.Court
{
    /// <summary>
    /// What a court pawn kind cannot say with Def fields alone: the material every piece of its
    /// generated gear is made from, and whether its members cast.
    ///
    /// Generation cannot pick these materials by itself. The four forest stuffs are
    /// allowedInStuffGeneration=false with commonality 0 (1.7/Defs/Materials/Stuff.xml), so
    /// PawnApparelGenerator.CanUseStuff (RimWorld/PawnApparelGenerator.cs:943-965) and the weapon pair
    /// filter (RimWorld/PawnWeaponGenerator.cs:66) drop every pair made of them; weaponStuffOverride
    /// and SpecificApparelRequirement.stuff sit behind the same check. The Def therefore names the
    /// target material per gear Def and <see cref="Patch_CourtGearMaterial"/> swaps it in once the
    /// garment or weapon exists.
    /// </summary>
    public class CourtGearExtension : DefModExtension
    {
        /// <summary>Gear Def to material. A piece not listed keeps whatever vanilla generated.</summary>
        public List<CourtGearMaterial> gear = new List<CourtGearMaterial>();

        /// <summary>
        /// True when the kind's members cast. This is the only thing that widens
        /// <see cref="SpellService.IsEligibleCaster"/> past player-controlled pawns, and it must be
        /// set explicitly: the sword guard, the sentinel and the archon carry the same extension and
        /// still cannot cast. Bloodline, worn spellbook and being spawned on a map stay required for everyone.
        /// </summary>
        public bool castsSpells;

        /// <summary>
        /// Candidate spells for a spawned caster's slot 1; one is chosen at random on spawn.
        /// </summary>
        public List<CourtSpellPreset> spells = new List<CourtSpellPreset>();

        public static CourtGearExtension For(Pawn pawn)
        {
            return pawn?.kindDef?.GetModExtension<CourtGearExtension>();
        }

        /// <summary>True only for kinds whose Def opts in; never inferred from having the extension.</summary>
        public static bool DeclaresCasting(Pawn pawn)
        {
            return For(pawn)?.castsSpells == true;
        }

        public CourtSpellPreset PickSpell()
        {
            if (spells.NullOrEmpty())
            {
                return null;
            }

            return spells.Count == 1 ? spells[0] : spells.RandomElement();
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }

            if (gear == null)
            {
                yield return "gear is null";
            }
            else
            {
                for (int i = 0; i < gear.Count; i++)
                {
                    CourtGearMaterial entry = gear[i];
                    if (entry == null || entry.thingDef == null)
                    {
                        yield return "gear[" + i + "] has no thingDef";
                        continue;
                    }

                    if (!entry.thingDef.MadeFromStuff)
                    {
                        yield return entry.thingDef.defName + " is not made from stuff, so a material cannot apply";
                        continue;
                    }

                    if (entry.stuffs.NullOrEmpty())
                    {
                        yield return entry.thingDef.defName + " names no material";
                        continue;
                    }

                    for (int j = 0; j < entry.stuffs.Count; j++)
                    {
                        ThingDef stuff = entry.stuffs[j];
                        if (stuff == null)
                        {
                            yield return entry.thingDef.defName + " has a null material at index " + j;
                        }
                        else if (!stuff.IsStuff)
                        {
                            yield return entry.thingDef.defName + ": " + stuff.defName + " is not a stuff";
                        }
                        else if (!stuff.stuffProps.CanMake(entry.thingDef))
                        {
                            yield return entry.thingDef.defName + " cannot be made from " + stuff.defName;
                        }
                    }
                }
            }

            if (!castsSpells)
            {
                yield break;
            }

            if (spells.NullOrEmpty())
            {
                yield return "castsSpells is set but spells is empty";
                yield break;
            }

            for (int p = 0; p < spells.Count; p++)
            {
                CourtSpellPreset preset = spells[p];
                if (preset == null)
                {
                    yield return "spells[" + p + "] is null";
                    continue;
                }

                if (preset.nameKey.NullOrEmpty())
                {
                    yield return "spells[" + p + "] nameKey is empty";
                }

                if (preset.glyphs.NullOrEmpty())
                {
                    yield return "spells[" + p + "] glyphs is empty";
                    continue;
                }

                bool allGlyphsKnown = true;
                for (int i = 0; i < preset.glyphs.Count; i++)
                {
                    if (DefDatabase<SpellGlyphDef>.GetNamedSilentFail(preset.glyphs[i]) == null)
                    {
                        yield return "spells[" + p + "].glyphs[" + i + "] '" + preset.glyphs[i] + "' is not a SpellGlyphDef";
                        allGlyphsKnown = false;
                    }
                }

                if (allGlyphsKnown && SpellDefs.Tuning != null)
                {
                    var probe = new SpellRecipe
                    {
                        name = preset.nameKey,
                        glyphs = new List<string>(preset.glyphs)
                    };
                    if (!SpellCompiler.TryValidate(probe, out string reason, requireColonyUnlock: false))
                    {
                        yield return "spells[" + p + "] is not a valid spell: " + reason;
                    }
                    else
                    {
                        SpellCastPlan plan = Verb_CastSpellStaff.AutoAttackPlan(probe, requireColonyUnlock: false);
                        if (plan == null || !plan.targets.Contains(SpellTargetClass.Humanlike))
                        {
                            yield return "spells[" + p + "] must be staff-castable at Humanlike targets";
                        }
                    }
                }
            }
        }
    }

    /// <summary>One named glyph chain preset available to a faction caster.</summary>
    public class CourtSpellPreset
    {
        public string nameKey;
        public List<string> glyphs = new List<string>();

        public SpellRecipe BuildRecipe()
        {
            return new SpellRecipe
            {
                name = nameKey.Translate().ToString(),
                glyphs = new List<string>(glyphs)
            };
        }
    }

    /// <summary>One gear Def and the material(s) the court makes it from; more than one is rolled per item.</summary>
    public class CourtGearMaterial
    {
        public ThingDef thingDef;

        public List<ThingDef> stuffs = new List<ThingDef>();

        public ThingDef PickStuff()
        {
            if (stuffs.NullOrEmpty())
            {
                return null;
            }

            return stuffs.Count == 1 ? stuffs[0] : stuffs.RandomElement();
        }
    }
}
