using System.Collections.Generic;
using RimWorld;
using Verse;
using WhisperOfTheForest.Mana;

namespace WhisperOfTheForest.Artillery
{
    public enum ManaModifierKind
    {
        Resonator,
        Damper
    }

    public sealed class CompProperties_ManaModifier : CompProperties
    {
        public ManaModifierKind kind;
        public float linkRadius;

        public CompProperties_ManaModifier()
        {
            compClass = typeof(CompManaModifier);
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
        {
            foreach (StatDrawEntry entry in base.SpecialDisplayStats(req))
            {
                yield return entry;
            }

            yield return new StatDrawEntry(
                StatCategoryDefOf.Building,
                "WotF_Stat_ManaLinkRadius".Translate(),
                string.Format("WotF_Stat_Unit_Cells".Translate(), linkRadius.ToString("0.#")),
                "WotF_Stat_ManaLinkRadius_Desc".Translate(),
                2600);
        }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
            {
                yield return error;
            }

            if (linkRadius <= 0f)
            {
                yield return "linkRadius must be positive";
            }
        }
    }

    /// <summary>
    /// Network-wide cannon draw modifier (Resonator raises draw %, Damper lowers draw %).
    /// Applies to the astral warp cannon on the same <see cref="ManaNetwork"/> whenever switched on.
    /// </summary>
    public sealed class CompManaModifier : ThingComp
    {
        internal ManaNetwork Network { get; set; }

        public CompProperties_ManaModifier Props => (CompProperties_ManaModifier)props;

        public float LinkRadius => Props.linkRadius;

        public ManaModifierKind Kind => Props.kind;

        public bool IsActive => parent.Spawned && ManaSwitchUtility.IsSwitchedOn(parent);

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            MapComponent_ManaNetwork.For(parent.Map)?.MarkDirty();
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            Network = null;
            MapComponent_ManaNetwork.For(map)?.MarkDirty();
        }

        public override string CompInspectStringExtra()
        {
            MapComponent_ManaNetwork graph = MapComponent_ManaNetwork.For(parent.Map);
            ManaNetwork network = graph?.NetworkNear(parent.Position, Props.linkRadius);
            if (network == null)
            {
                return "WotF_Cannon_NoNetwork".Translate();
            }

            if (!ManaSwitchUtility.IsSwitchedOn(parent))
            {
                return "WotF_ManaSwitch_Off".Translate();
            }

            return Kind == ManaModifierKind.Resonator
                ? "WotF_Cannon_ResonatorActive".Translate()
                : "WotF_Cannon_DamperActive".Translate();
        }
    }
}
