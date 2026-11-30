using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.Sound;

namespace WhisperOfTheForest.Artillery
{
    public sealed class CompProperties_StarlightDesignator : CompProperties_ApparelVerbOwner
    {
        public int beaconDurationTicks;
        public int cooldownTicks;
        public SoundDef designateSound;

        public CompProperties_StarlightDesignator()
        {
            compClass = typeof(CompStarlightDesignator);
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
        {
            foreach (StatDrawEntry entry in base.SpecialDisplayStats(req))
            {
                yield return entry;
            }

            float durSec = beaconDurationTicks / (float)GenTicks.TicksPerRealSecond;
            float cdSec = cooldownTicks / (float)GenTicks.TicksPerRealSecond;
            yield return new StatDrawEntry(
                StatCategoryDefOf.Apparel,
                "WotF_Stat_BeaconDuration".Translate(),
                string.Format("WotF_Stat_Unit_Seconds".Translate(), durSec.ToString("0.#")),
                "WotF_Stat_BeaconDuration_Desc".Translate(),
                2620);
            yield return new StatDrawEntry(
                StatCategoryDefOf.Apparel,
                "WotF_Stat_DesignatorCooldown".Translate(),
                string.Format("WotF_Stat_Unit_Seconds".Translate(), cdSec.ToString("0.#")),
                "WotF_Stat_DesignatorCooldown_Desc".Translate(),
                2615);
        }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
            {
                yield return error;
            }

            if (beaconDurationTicks <= 0)
            {
                yield return "beaconDurationTicks must be positive";
            }

            if (cooldownTicks < 0)
            {
                yield return "cooldownTicks must not be negative";
            }
        }
    }

    /// <summary>
    /// Reusable long-range artillery designator worn in the utility/belt slot. Lets any colonist
    /// (spellcaster or not) paint a cell or unit at long range to raise an <see cref="Thing_AstralBeacon"/>.
    /// </summary>
    public sealed class CompStarlightDesignator : CompApparelVerbOwner
    {
        private int nextAvailableTick;

        public new CompProperties_StarlightDesignator Props => (CompProperties_StarlightDesignator)props;

        public int CooldownRemainingTicks =>
            nextAvailableTick > Find.TickManager.TicksGame
                ? nextAvailableTick - Find.TickManager.TicksGame
                : 0;

        public override string GizmoExtraLabel
        {
            get
            {
                int rem = CooldownRemainingTicks;
                if (rem <= 0)
                {
                    return null;
                }

                float sec = rem / (float)GenTicks.TicksPerRealSecond;
                return sec.ToString("0") + "s";
            }
        }

        public override bool CanBeUsed(out string reason)
        {
            if (!base.CanBeUsed(out reason))
            {
                return false;
            }

            int rem = CooldownRemainingTicks;
            if (rem > 0)
            {
                float sec = rem / (float)GenTicks.TicksPerRealSecond;
                reason = string.Format("WotF_Designator_OnCooldown".Translate(), sec.ToString("0.#"));
                return false;
            }

            return true;
        }

        public override void UsedOnce()
        {
            base.UsedOnce();
            nextAvailableTick = Find.TickManager.TicksGame + Props.cooldownTicks;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextAvailableTick, "nextAvailableTick", 0);
        }
    }

    /// <summary>Custom verb for <see cref="CompStarlightDesignator"/>: marks a cell or pawn at range.</summary>
    public sealed class Verb_DesignateAstralTarget : Verb
    {
        public override bool ValidateTarget(LocalTargetInfo target, bool showMessages = true)
        {
            if (!base.ValidateTarget(target, showMessages))
            {
                return false;
            }

            Map map = caster?.Map;
            if (map == null || !target.Cell.InBounds(map) || target.Cell.Fogged(map))
            {
                if (showMessages)
                {
                    Messages.Message("WotF_Designator_InvalidTarget".Translate(), MessageTypeDefOf.RejectInput, false);
                }

                return false;
            }

            return true;
        }

        protected override bool TryCastShot()
        {
            Pawn wearer = CasterPawn;
            Map map = wearer?.Map;
            if (wearer == null || map == null || !currentTarget.IsValid)
            {
                return false;
            }

            CompStarlightDesignator comp = EquipmentSource?.TryGetComp<CompStarlightDesignator>();
            if (comp == null)
            {
                WotfLog.Error(WotfLog.ModuleArtillery, "Verb_DesignateAstralTarget fired without CompStarlightDesignator");
                return false;
            }

            Pawn tracked = currentTarget.Thing as Pawn;
            if (tracked != null && (tracked.Dead || tracked.Destroyed))
            {
                tracked = null;
            }

            IntVec3 cell = tracked != null ? tracked.Position : currentTarget.Cell;
            if (!cell.InBounds(map))
            {
                return false;
            }

            Thing_AstralBeacon beacon = AstralBeaconRegistry.SpawnOrRefreshBeacon(
                map,
                cell,
                tracked,
                comp.Props.beaconDurationTicks,
                AstralBeaconSource.Designator,
                wearer.Faction);
            if (beacon == null)
            {
                return false;
            }

            comp.UsedOnce();
            if (map == Find.CurrentMap && comp.Props.designateSound != null)
            {
                comp.Props.designateSound.PlayOneShot(new TargetInfo(cell, map));
            }

            Messages.Message(
                string.Format("WotF_Designator_Placed".Translate(), wearer.LabelShortCap),
                beacon,
                MessageTypeDefOf.NeutralEvent,
                false);
            return true;
        }
    }
}
