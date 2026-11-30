using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using WhisperOfTheForest.Artillery;
using WhisperOfTheForest.Equipment;

namespace WhisperOfTheForest.Spells
{
    public sealed class HexEffect : SpellEffect
    {
        private int hexDurationTicks;
        private bool useArea;
        private float targetRadius;

        public HexEffect()
        {
        }

        public HexEffect(int hexDurationTicks, bool useArea, float targetRadius)
        {
            this.hexDurationTicks = hexDurationTicks;
            this.useArea = useArea;
            this.targetRadius = targetRadius;
        }
        public override string DiagnosticName => "hex";
        public override SoundDef ResolveSound => SpellDefs.Glyph(SpellDefs.EffectHex)?.resolveSound;
        public override void AppendSummary(List<string> lines, int indent)
        {
            lines.Add(SummaryIndent(indent) + SpellText.TF("WotF_SpellPlan.EffectHex",
                FormatSeconds(hexDurationTicks), FormatAreaSuffix(useArea, targetRadius)));
        }
        public override int Execute(Thing caster, Thing primary, IntVec3 cell, Map map)
        {
            List<Thing> targets = SpellExecutor.CollectTargets(useArea, targetRadius, primary, cell, map,
                SpellTargets.CanBeHealed);
            int affected = SpellEffectRuntime.ApplyTimedState(hexDurationTicks, targets, SpellEffectDefs.HediffHex);

            // Hex natively acts as an astral artillery lock-on beacon: hitting a single unit tracks that
            // unit (pairing incoming damage amp with moving lock-on); hitting ground or an area anchors at cell.
            if (map != null && cell.InBounds(map) && caster?.Faction == Faction.OfPlayer)
            {
                Pawn trackedPawn = !useArea && targets.Count == 1 ? targets[0] as Pawn : null;
                Thing_AstralBeacon beacon = AstralBeaconRegistry.SpawnOrRefreshBeacon(
                    map, cell, trackedPawn, hexDurationTicks, AstralBeaconSource.Hex, caster.Faction);
                if (beacon != null && affected == 0)
                {
                    affected = 1;
                }
            }

            return affected;
        }
        public override void ExposeData()
        {
            Scribe_Values.Look(ref hexDurationTicks, "hexDurationTicks");
            Scribe_Values.Look(ref useArea, "useArea");
            Scribe_Values.Look(ref targetRadius, "targetRadius");
        }
    }
    public sealed class HexGlyphDef : EffectGlyphDef
    {
        public int hexDurationTicks;
        public override SpellEffect Compile(IReadOnlyList<SpellGlyphDef> augments,
            SpellStaffModifiers staff, SpellPayload payload = null)
        {
            float area = radius;
            int duration = hexDurationTicks;
            bool useArea = false;
            for (int i = 0; i < augments.Count; i++)
            {
                SpellGlyphDef augment = augments[i];
                if (augment.defName == SpellDefs.AugmentAoe)
                {
                    useArea = true;
                    area += augment.radius;
                }
                else if (augment.defName == SpellDefs.AugmentExtend || augment.defName == SpellDefs.AugmentShorten)
                    duration = Duration(duration, hexDurationTicks, augment);
            }
            if (duration > 0 && staff != null)
                duration = Mathf.Max(1, Mathf.RoundToInt(duration * staff.durationFactor));
            return new HexEffect(duration, useArea, area);
        }
        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (hexDurationTicks <= 0) yield return "Hex needs a positive duration";
            foreach (string error in AreaErrors(radius)) yield return error;
        }

    }
}

