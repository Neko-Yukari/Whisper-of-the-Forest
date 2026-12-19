using System.Collections.Generic;
using Verse;

namespace WhisperOfTheForest.Spells
{
    /// <summary>
    /// What one cast of a spell costs and pays back: mana and neural heat spent at release, and the
    /// bloodline experience the caster gains for it. Like <see cref="SpellTiming"/>, every rune adds
    /// its own numbers and the book freezes the sum when it creates the spell, so a later Def edit
    /// cannot reprice a spell that is already in a slot.
    ///
    /// The cast checks the cost when it begins and spends it when the spell is released; an
    /// interrupted cast spends nothing.
    /// </summary>
    public class SpellCost : IExposable
    {
        public float mana;
        public float entropy;
        public float experience;

        public bool IsFree => mana <= 0f && entropy <= 0f;

        /// <summary>
        /// Computes the volley ratio and whole-spell mana/time multipliers when
        /// <see cref="SpellDefs.AugmentSplit"/> binds to the leading Form glyph.
        /// </summary>
        public static bool TryComputeSplitMultipliers(
            IReadOnlyList<string> glyphs,
            out float volleyRatio,
            out float manaMultiplier,
            out float timeMultiplier)
        {
            volleyRatio = 1f;
            manaMultiplier = 1f;
            timeMultiplier = 1f;
            if (glyphs == null || glyphs.Count < 2)
            {
                return false;
            }

            SpellGlyphDef form = SpellDefs.Glyph(glyphs[0]);
            if (form == null || form.kind != SpellGlyphKind.Form)
            {
                return false;
            }

            int baseCount = form.projectile != null
                ? form.projectile.missileCount
                : (form.orbit != null ? form.orbit.count : 0);
            if (baseCount <= 0)
            {
                return false;
            }

            int cap = SpellDefs.Tuning?.maxMissiles ?? 0;
            int finalCount = baseCount;
            SpellGlyphDef splitDef = null;

            for (int i = 1; i < glyphs.Count; i++)
            {
                SpellGlyphDef aug = SpellDefs.Glyph(glyphs[i]);
                if (aug == null || aug.kind != SpellGlyphKind.Augment)
                {
                    break;
                }

                if (aug.defName == SpellDefs.AugmentSplit && form.AcceptsAugment(aug.defName))
                {
                    finalCount += aug.missiles;
                    if (cap > 0 && finalCount > cap)
                    {
                        finalCount = cap;
                    }

                    splitDef = aug;
                }
            }

            if (splitDef == null || finalCount <= baseCount)
            {
                return false;
            }

            volleyRatio = finalCount / (float)baseCount;
            float extraRatio = volleyRatio - 1f;
            manaMultiplier = 1f + extraRatio * splitDef.splitManaFactorPerExtra;
            timeMultiplier = 1f + extraRatio * splitDef.splitTimeFactorPerExtra;
            return true;
        }

        /// <summary>
        /// Sums the numbers the runes declare, then applies any Split volley multipliers on mana
        /// and bloodline experience. An unknown rune contributes nothing; validation refuses that
        /// chain before a cost is ever derived from it.
        /// </summary>
        public static SpellCost Derive(IReadOnlyList<string> glyphs)
        {
            var cost = new SpellCost();
            if (glyphs == null)
            {
                return cost;
            }

            for (int i = 0; i < glyphs.Count; i++)
            {
                SpellGlyphDef glyph = SpellDefs.Glyph(glyphs[i]);
                if (glyph == null)
                {
                    continue;
                }

                cost.mana += glyph.manaCost;
                cost.entropy += glyph.entropyCost;
                cost.experience += glyph.experience;
            }

            if (TryComputeSplitMultipliers(glyphs, out float volleyRatio, out float manaMult, out _))
            {
                cost.mana *= manaMult;
                cost.experience *= volleyRatio;
            }

            return cost;
        }

        public SpellCost Copy()
        {
            return new SpellCost
            {
                mana = mana,
                entropy = entropy,
                experience = experience
            };
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref mana, "mana", 0f);
            Scribe_Values.Look(ref entropy, "entropy", 0f);
            Scribe_Values.Look(ref experience, "experience", 0f);
        }

        public override string ToString()
        {
            return "mana " + mana.ToString("0.#") + " / entropy " + entropy.ToString("0.#")
                   + " / xp " + experience.ToString("0.#");
        }
    }
}
