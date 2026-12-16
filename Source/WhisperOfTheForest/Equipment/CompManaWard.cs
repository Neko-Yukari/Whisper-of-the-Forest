using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using WhisperOfTheForest.Race;

namespace WhisperOfTheForest.Equipment
{
    /// <summary>
    /// XML-configured parameters for toggleable B1 mana damage-sharing on worn apparel.
    /// </summary>
    public class CompProperties_ManaWard : CompProperties
    {
        /// <summary>Fraction of incoming external violence damage redirected into mana, in (0, 1).</summary>
        public float absorbFraction;

        /// <summary>Mana spent per point of mitigated damage.</summary>
        public float manaPerDamage;

        /// <summary>Fraction of max mana kept unspendable by the ward, in [0, 1).</summary>
        public float reserveManaFraction;

        /// <summary>Whether newly created or loaded legacy apparel starts with mana ward active.</summary>
        public bool defaultEnabled = true;

        /// <summary>Texture path for the wearer's toggle gizmo.</summary>
        public string iconPath;

        public CompProperties_ManaWard()
        {
            compClass = typeof(CompManaWard);
        }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
            {
                yield return error;
            }

            if (absorbFraction <= 0f || absorbFraction >= 1f)
            {
                yield return parentDef.defName + " mana ward absorbFraction must be in (0, 1).";
            }

            if (manaPerDamage <= 0f)
            {
                yield return parentDef.defName + " mana ward manaPerDamage must be positive.";
            }

            if (reserveManaFraction < 0f || reserveManaFraction >= 1f)
            {
                yield return parentDef.defName + " mana ward reserveManaFraction must be in [0, 1).";
            }

            if (string.IsNullOrWhiteSpace(iconPath))
            {
                yield return parentDef.defName + " mana ward iconPath must not be empty.";
            }
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
        {
            foreach (StatDrawEntry entry in base.SpecialDisplayStats(req))
            {
                yield return entry;
            }

            yield return new StatDrawEntry(
                StatCategoryDefOf.Apparel,
                "WotF_Stat_ManaWardShare".Translate(),
                absorbFraction.ToStringPercent(),
                string.Format("WotF_Stat_ManaWardShare_Desc".Translate(), absorbFraction.ToStringPercent()),
                2736);

            yield return new StatDrawEntry(
                StatCategoryDefOf.Apparel,
                "WotF_Stat_ManaWardRatio".Translate(),
                string.Format("WotF_Stat_ManaWardRatio_Val".Translate(), manaPerDamage.ToString("0.##")),
                "WotF_Stat_ManaWardRatio_Desc".Translate(),
                2735);

            yield return new StatDrawEntry(
                StatCategoryDefOf.Apparel,
                "WotF_Stat_ManaWardReserve".Translate(),
                reserveManaFraction.ToStringPercent(),
                "WotF_Stat_ManaWardReserve_Desc".Translate(),
                2734);
        }
    }

    /// <summary>
    /// Redirects a fixed share of incoming combat damage to the wearer's bloodline mana when enabled.
    /// Runs from <see cref="Patch_ManaWardDamage"/> on <c>Pawn.PreApplyDamage</c> because vanilla passes
    /// <see cref="DamageInfo"/> by value into <c>Apparel.CheckPreAbsorbDamage</c>.
    /// </summary>
    public class CompManaWard : ThingComp
    {
        private bool wardEnabled = true;

        public CompProperties_ManaWard Props => (CompProperties_ManaWard)props;

        public bool WardEnabled
        {
            get => wardEnabled;
            set => wardEnabled = value;
        }

        /// <summary>
        /// Computes post-mitigation damage and mana spent while enforcing the reserve floor.
        /// </summary>
        public static (float remainingDamage, float manaSpent) Resolve(
            float incomingDamage,
            float currentMana,
            float maxMana,
            float absorbFraction,
            float manaPerDamage,
            float reserveManaFraction)
        {
            if (incomingDamage <= 0f)
            {
                return (incomingDamage, 0f);
            }

            float reserve = Mathf.Max(0f, maxMana * reserveManaFraction);
            float spendable = Mathf.Max(0f, currentMana - reserve);
            if (spendable <= 0f)
            {
                return (incomingDamage, 0f);
            }

            float absorbed = Mathf.Min(incomingDamage * absorbFraction, spendable / manaPerDamage);
            if (absorbed <= 0f)
            {
                return (incomingDamage, 0f);
            }

            float manaSpent = Mathf.Min(spendable, absorbed * manaPerDamage);
            return (Mathf.Max(0f, incomingDamage - absorbed), manaSpent);
        }

        public override void Initialize(CompProperties props)
        {
            base.Initialize(props);
            wardEnabled = Props.defaultEnabled;
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref wardEnabled, "manaWardEnabled", Props.defaultEnabled);
        }

        public override string CompInspectStringExtra()
        {
            return wardEnabled
                ? string.Format(
                    "WotF_ManaWard.Inspect.On".Translate(),
                    Props.absorbFraction.ToStringPercent(),
                    Props.manaPerDamage.ToString("0.##"))
                : "WotF_ManaWard.Inspect.Off".Translate();
        }

        public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetWornGizmosExtra())
            {
                yield return gizmo;
            }

            Pawn wearer = (parent as Apparel)?.Wearer;
            if (wearer == null || wearer.Faction != Faction.OfPlayer)
            {
                yield break;
            }

            var toggle = new Command_Toggle
            {
                defaultLabel = "WotF_ManaWard.Gizmo.Label".Translate(),
                defaultDesc = string.Format(
                    "WotF_ManaWard.Gizmo.Desc".Translate(),
                    Props.absorbFraction.ToStringPercent(),
                    Props.manaPerDamage.ToString("0.##"),
                    Props.reserveManaFraction.ToStringPercent()),
                icon = ContentFinder<Texture2D>.Get(Props.iconPath),
                isActive = () => wardEnabled,
                toggleAction = delegate { wardEnabled = !wardEnabled; }
            };

            if (Gene_ForestBloodline.Get(wearer) == null)
            {
                toggle.Disable("WotF_ManaWard.Gizmo.NoBloodline".Translate());
            }

            yield return toggle;
        }

        public bool TryMitigate(Pawn wearer, ref DamageInfo dinfo)
        {
            if (!wardEnabled)
            {
                return false;
            }

            Gene_ForestBloodline bloodline = Gene_ForestBloodline.Get(wearer);
            if (bloodline == null)
            {
                return false;
            }

            (float remainingDamage, float manaSpent) = Resolve(
                dinfo.Amount,
                bloodline.CurrentMana,
                bloodline.MaxMana,
                Props.absorbFraction,
                Props.manaPerDamage,
                Props.reserveManaFraction);
            if (manaSpent <= 0f)
            {
                return false;
            }

            float clampedSpend = Mathf.Min(manaSpent, bloodline.CurrentMana);
            if (!bloodline.TrySpendMana(clampedSpend))
            {
                return false;
            }

            float original = dinfo.Amount;
            dinfo.SetAmount(remainingDamage);
            WotfLog.Debug(
                WotfLog.ModuleSpell,
                parent.LabelShort + " mana ward on " + wearer.LabelShort + ": "
                + original.ToString("0.#") + " -> " + remainingDamage.ToString("0.#")
                + " (-" + clampedSpend.ToString("0.#") + " mana)");
            return true;
        }
    }
}
