using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using WhisperOfTheForest.Spells;
using WhisperOfTheForest.Vfx;

namespace WhisperOfTheForest.Artillery
{
    /// <summary>
    /// Incoming indirect astral warp bombardment spawned directly on the target map (local or cross-map).
    /// Handles the warning countdown (tracking a live beacon if linked), safe snapshot-based AoE impact
    /// damage with radial falloff and building scaling, and the lingering starlight crater aftermath.
    /// </summary>
    public sealed class Thing_AstralStrike : Thing
    {
        public const string ThingDefName = "WotF_AstralStrike";

        private Thing launcher;
        private ThingDef launcherDef;
        private Thing_AstralBeacon trackedBeacon;
        private RulePackDef combatLogRules;
        private string impactVfxDefName;

        private float manaSpent;
        private float damage;
        private float edgeDamageFactor;
        private float armorPenetration;
        private float aftermathArmorPenetrationFactor;
        private float buildingDamageFactor;
        private int impactStaggerTicks;
        private float radius;
        private int tierIndex;
        private float vfxIntensity;
        private float powerNormalized;

        private int warningTotalTicks;
        private int impactTick;
        private int aftermathEndTick;
        private int aftermathPulseIntervalTicks;
        private int nextAftermathPulseTick;
        private float aftermathDamagePerPulse;
        private bool detonated;
        private bool isCrossMap;

        private VfxHandle vfx;

        public void Configure(
            Thing launcher,
            Thing_AstralBeacon trackedBeacon,
            RulePackDef combatLogRules,
            string impactVfxDefName,
            AstralShotEvaluation eval,
            float edgeDamageFactor,
            float armorPenetration,
            float aftermathArmorPenetrationFactor,
            float buildingDamageFactor,
            int impactStaggerTicks,
            int flightTicks,
            bool isCrossMap)
        {
            this.launcher = launcher;
            launcherDef = launcher?.def;
            this.trackedBeacon = trackedBeacon;
            this.combatLogRules = combatLogRules;
            this.impactVfxDefName = impactVfxDefName;

            manaSpent = eval.ManaToSpend;
            damage = eval.Damage;
            this.edgeDamageFactor = edgeDamageFactor;
            this.armorPenetration = armorPenetration;
            this.aftermathArmorPenetrationFactor = aftermathArmorPenetrationFactor;
            this.buildingDamageFactor = buildingDamageFactor;
            this.impactStaggerTicks = impactStaggerTicks;
            radius = eval.Radius;
            tierIndex = eval.TierIndex;
            vfxIntensity = eval.VfxIntensity;
            powerNormalized = eval.PowerNormalized;

            int now = Find.TickManager.TicksGame;
            warningTotalTicks = Math.Max(1, flightTicks);
            impactTick = now + warningTotalTicks;
            aftermathPulseIntervalTicks = Math.Max(1, eval.AftermathPulseIntervalTicks);
            aftermathEndTick = impactTick + Math.Max(0, eval.AftermathDurationTicks);
            nextAftermathPulseTick = impactTick + aftermathPulseIntervalTicks;
            aftermathDamagePerPulse = eval.AftermathDamagePerPulse;
            this.isCrossMap = isCrossMap;
            detonated = false;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (impactVfxDefName.NullOrEmpty())
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            int totalWarning = warningTotalTicks > 0 ? warningTotalTicks : Math.Max(1, impactTick - now);
            int aftermathTotal = Math.Max(0, aftermathEndTick - impactTick);
            int initialElapsed = detonated
                ? Math.Max(0, now - impactTick)
                : Math.Max(0, now - (impactTick - totalWarning));
            vfx = VfxService.Play(new VfxRequest
            {
                map = map,
                follow = this,
                origin = DrawPos,
                target = DrawPos,
                width = radius * 2f,
                warningTicks = totalWarning,
                aftermathTicks = aftermathTotal,
                initialElapsedTicks = initialElapsed,
                powerNormalized = powerNormalized,
                vfxIntensity = vfxIntensity,
                powerTier = tierIndex,
                theme = SpellDefs.Tuning?.defaultTheme,
                vfxDefName = impactVfxDefName,
                initialState = detonated ? VfxStates.Sustain : null
            });
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            vfx?.End();
            vfx = null;
            base.DeSpawn(mode);
        }

        protected override void Tick()
        {
            base.Tick();
            if (!Spawned)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            if (!detonated)
            {
                if (trackedBeacon != null && trackedBeacon.Spawned && !trackedBeacon.IsExpired && trackedBeacon.Map == Map)
                {
                    if (trackedBeacon.Position != Position && trackedBeacon.Position.InBounds(Map))
                    {
                        Position = trackedBeacon.Position;
                    }
                }

                if (now >= impactTick)
                {
                    Detonate();
                }

                return;
            }

            if (now >= aftermathEndTick)
            {
                Destroy();
                return;
            }

            if (aftermathDamagePerPulse > 0f && now >= nextAftermathPulseTick)
            {
                nextAftermathPulseTick = now + aftermathPulseIntervalTicks;
                PulseAftermath();
            }
        }

        private void Detonate()
        {
            detonated = true;
            vfx?.Trigger(VfxStates.Impact);

            // Snapshot targets first: dealing damage can kill pawns or spawn filth/corpses and mutate map lists.
            var targets = new List<Thing>();
            var seen = new HashSet<Thing>();
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(Position, Map, radius, true))
            {
                if (thing != null && thing != this && SpellTargets.CanTakeDamage(thing) && seen.Add(thing))
                {
                    targets.Add(thing);
                }
            }

            Thing instigator = launcher != null && !launcher.Destroyed ? launcher : null;
            var source = new SpellDamageSource { logRules = combatLogRules };
            int hitCount = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                Thing target = targets[i];
                if (target.Destroyed || !target.Spawned || target.Map != Map)
                {
                    continue;
                }

                float dist = (target.Position - Position).LengthHorizontal;
                float raw = AstralCannonRules.ComputeRadialDamage(damage, dist, radius, edgeDamageFactor);
                float finalDamage = AstralCannonRules.ApplyBuildingFactor(raw, target is Building, buildingDamageFactor);
                if (finalDamage < 1f)
                {
                    continue;
                }

                float angle = target.Position != Position
                    ? (target.Position - Position).AngleFlat
                    : Rand.RangeInclusive(0, 359);

                SpellDamage.Deal(
                    target,
                    SpellDamage.ArcaneForce,
                    finalDamage,
                    armorPenetration,
                    instigator,
                    source,
                    out DamageWorker.DamageResult result,
                    angle: angle,
                    allowDamagePropagation: true,
                    bodyDepth: BodyPartDepth.Outside,
                    spawnFilth: true);
                hitCount++;

                if (impactStaggerTicks > 0 && target is Pawn pawn && result != null && result.wounded && pawn.stances != null && !pawn.Dead)
                {
                    pawn.stances.stagger.StaggerFor(impactStaggerTicks);
                }
            }

            WotfLog.Info(WotfLog.ModuleArtillery,
                "astral strike impact at " + Position + " (map=" + (Map.Parent?.Label ?? Map.uniqueID.ToString())
                + ", crossMap=" + isCrossMap + ", mana=" + manaSpent.ToString("0.#")
                + ", tier=" + (tierIndex + 1) + ", radius=" + radius.ToString("0.#")
                + ", centerDmg=" + damage.ToString("0.#") + ", hits=" + hitCount + ")");

            if (Find.TickManager.TicksGame >= aftermathEndTick)
            {
                Destroy();
            }
        }

        private void PulseAftermath()
        {
            vfx?.Trigger(VfxStates.Pulse);
            var pawns = new List<Pawn>();
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(Position, Map, radius, true))
            {
                if (thing is Pawn pawn && SpellTargets.CanTakeDamage(pawn))
                {
                    pawns.Add(pawn);
                }
            }

            Thing instigator = launcher != null && !launcher.Destroyed ? launcher : null;
            var source = new SpellDamageSource { logRules = combatLogRules };

            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn.Destroyed || !pawn.Spawned || pawn.Map != Map || pawn.Dead)
                {
                    continue;
                }

                SpellDamage.Deal(
                    pawn,
                    SpellDamage.ArcaneForce,
                    aftermathDamagePerPulse,
                    armorPenetration * aftermathArmorPenetrationFactor,
                    instigator,
                    source,
                    allowDamagePropagation: false);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref launcher, "launcher");
            Scribe_Defs.Look(ref launcherDef, "launcherDef");
            Scribe_References.Look(ref trackedBeacon, "trackedBeacon");
            Scribe_Defs.Look(ref combatLogRules, "combatLogRules");
            Scribe_Values.Look(ref impactVfxDefName, "impactVfxDefName");
            Scribe_Values.Look(ref manaSpent, "manaSpent");
            Scribe_Values.Look(ref damage, "damage");
            Scribe_Values.Look(ref edgeDamageFactor, "edgeDamageFactor");
            Scribe_Values.Look(ref armorPenetration, "armorPenetration");
            Scribe_Values.Look(ref aftermathArmorPenetrationFactor, "aftermathArmorPenetrationFactor");
            Scribe_Values.Look(ref buildingDamageFactor, "buildingDamageFactor");
            Scribe_Values.Look(ref impactStaggerTicks, "impactStaggerTicks");
            Scribe_Values.Look(ref radius, "radius");
            Scribe_Values.Look(ref tierIndex, "tierIndex");
            Scribe_Values.Look(ref vfxIntensity, "vfxIntensity");
            Scribe_Values.Look(ref powerNormalized, "powerNormalized");
            Scribe_Values.Look(ref warningTotalTicks, "warningTotalTicks");
            Scribe_Values.Look(ref impactTick, "impactTick");
            Scribe_Values.Look(ref aftermathEndTick, "aftermathEndTick");
            Scribe_Values.Look(ref aftermathPulseIntervalTicks, "aftermathPulseIntervalTicks", 60);
            Scribe_Values.Look(ref nextAftermathPulseTick, "nextAftermathPulseTick");
            Scribe_Values.Look(ref aftermathDamagePerPulse, "aftermathDamagePerPulse");
            Scribe_Values.Look(ref detonated, "detonated");
            Scribe_Values.Look(ref isCrossMap, "isCrossMap");
        }
    }
}
