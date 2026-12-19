using System.Collections.Generic;
using Verse;
using WhisperOfTheForest.Vfx;

namespace WhisperOfTheForest.Spells
{
    /// <summary>
    /// The numbers a composite form owns. They are copied into the compiled plan, so a cast keeps the
    /// numbers it started with even if the Def is edited later (dev mode) and so a save carries them.
    ///
    /// These are spell parameters only: how wide the corridor is, how far it reaches and how much
    /// damage one hit does. How long the shot takes belongs to the rune's <see cref="SpellTiming"/>
    /// (its channel), and everything about how the effect looks belongs to the Vfx Def named by
    /// <see cref="vfxDef"/>, which is why no colour, beam or screen value appears here.
    /// </summary>
    public class SpellRailgunSpec : IExposable, ISpellSpecialSpec
    {
        /// <summary>Placeholder damage per hit; not a balance conclusion.</summary>
        public float damage = 120f;

        /// <summary>Armour penetration.</summary>
        public float armorPenetration = 1.0f;

        /// <summary>Fraction of corridor damage focused on the pierced internal organ of a pawn target.</summary>
        public float organDamageFactor = 0.65f;

        /// <summary>Fraction of corridor damage dealt to the enclosing outer shell on entry and exit.</summary>
        public float throughOuterDamageFactor = 0.175f;

        /// <summary>Body-part tags prioritized when selecting an internal organ to pierce.</summary>
        public List<BodyPartTagDef> organTags = new List<BodyPartTagDef>();

        /// <summary>Full corridor width in cells; a target within half of it is hit.</summary>
        public float hitWidth = 2.5f;

        /// <summary>Maximum corridor length in cells; 0 or less means the whole map.</summary>
        public float range = 0f;

        /// <summary>Semantic visual request name. The spell never names colours, beams or screens.</summary>
        public string vfxDef = SpellDefs.VfxRailgun;

        public SpellDamageSource logSource;

        public string Release(SpellCast cast)
        {
            string report = RailgunCastService.Resolve(cast.map, cast.caster, cast.cell, this);
            if (!report.StartsWith("railgun dropped:", System.StringComparison.Ordinal))
            {
                cast.specialChannelVfx?.Trigger(VfxStates.Release);
            }
            else
            {
                cast.specialChannelVfx?.End();
            }

            cast.specialChannelVfx = null;
            return report;
        }

        public float Range => range;

        public void BeginChannel(SpellCast cast)
        {
            cast.specialChannelVfx = RailgunCastService.PlayCharge(
                cast.map, cast.caster, cast.cell, this, cast.plan.timing.channelTicks);
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref damage, "damage", 120f);
            Scribe_Values.Look(ref armorPenetration, "armorPenetration", 1.0f);
            Scribe_Values.Look(ref organDamageFactor, "organDamageFactor", 0.65f);
            Scribe_Values.Look(ref throughOuterDamageFactor, "throughOuterDamageFactor", 0.175f);
            Scribe_Collections.Look(ref organTags, "organTags", LookMode.Def);
            Scribe_Values.Look(ref hitWidth, "hitWidth", 2.5f);
            Scribe_Values.Look(ref range, "range", 0f);
            Scribe_Values.Look(ref vfxDef, "vfxDef");
            Scribe_Deep.Look(ref logSource, "logSource");
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (logSource == null)
                {
                    logSource = SpellDamageSource.FromGlyph(SpellDefs.Glyph(SpellDefs.SuperRailgun));
                }

                if (organTags == null || organTags.Count == 0)
                {
                    List<BodyPartTagDef> defTags = SpellDefs.Glyph(SpellDefs.SuperRailgun)?.railgun?.organTags;
                    organTags = defTags != null ? new List<BodyPartTagDef>(defTags) : new List<BodyPartTagDef>();
                }
            }
        }

        public SpellRailgunSpec Copy()
        {
            return new SpellRailgunSpec
            {
                damage = damage,
                armorPenetration = armorPenetration,
                organDamageFactor = organDamageFactor,
                throughOuterDamageFactor = throughOuterDamageFactor,
                organTags = organTags != null ? new List<BodyPartTagDef>(organTags) : new List<BodyPartTagDef>(),
                hitWidth = hitWidth,
                range = range,
                vfxDef = vfxDef,
                logSource = logSource?.Copy()
            };
        }
    }
}
