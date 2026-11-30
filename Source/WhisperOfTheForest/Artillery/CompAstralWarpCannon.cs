using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using WhisperOfTheForest.Mana;
using WhisperOfTheForest.Spells;
using WhisperOfTheForest.Vfx;

namespace WhisperOfTheForest.Artillery
{
    public sealed class CompProperties_AstralWarpCannon : CompProperties
    {
        public float linkRadius;
        public float minRange;

        public float baseDrawFraction;
        public float minDrawFraction;
        public float maxDrawFraction;
        public float resonatorFractionDelta;
        public float damperFractionDelta;
        public float minManaToFire;

        public float baseDamage;
        public float damageScale;
        public float damageExponent;
        public float edgeDamageFactor;
        public float armorPenetration;
        public float aftermathArmorPenetrationFactor;
        public float buildingDamageFactor;
        public int impactStaggerTicks;
        public float intraTierChargeProgress;
        public float intraTierVfxProgress;

        public int cooldownTicks;
        public int flightTicksLocal;
        public int flightTicksCrossMap;
        public float crossMapCoreCost;

        public string chargeVfxDefName;
        public string impactVfxDefName;
        public RulePackDef combatLogRules;
        public List<AstralCannonTier> tiers = new List<AstralCannonTier>();

        public CompProperties_AstralWarpCannon()
        {
            compClass = typeof(CompAstralWarpCannon);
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
            yield return new StatDrawEntry(
                StatCategoryDefOf.Building,
                "WotF_Stat_CannonDrawBase".Translate(),
                baseDrawFraction.ToStringPercent(),
                "WotF_Stat_CannonDrawBase_Desc".Translate(),
                2595);
            yield return new StatDrawEntry(
                StatCategoryDefOf.Building,
                "WotF_Stat_CannonMinMana".Translate(),
                minManaToFire.ToString("0.#"),
                "WotF_Stat_CannonMinMana_Desc".Translate(),
                2590);
            if (tiers != null && tiers.Count > 0)
            {
                yield return new StatDrawEntry(
                    StatCategoryDefOf.Building,
                    "WotF_Stat_CannonMaxRadius".Translate(),
                    string.Format("WotF_Stat_Unit_Cells".Translate(), tiers[tiers.Count - 1].radius.ToString("0.#")),
                    "WotF_Stat_CannonMaxRadius_Desc".Translate(),
                    2585);
            }
        }

        public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
        {
            foreach (string error in base.ConfigErrors(parentDef))
            {
                yield return error;
            }

            if (linkRadius <= 0f) yield return "linkRadius must be positive";
            if (minRange < 0f) yield return "minRange must not be negative";
            if (minDrawFraction <= 0f || maxDrawFraction > 1f || minDrawFraction > maxDrawFraction)
                yield return "0 < minDrawFraction <= maxDrawFraction <= 1 is required";
            if (baseDrawFraction < minDrawFraction || baseDrawFraction > maxDrawFraction)
                yield return "baseDrawFraction must lie inside [minDrawFraction, maxDrawFraction]";
            if (resonatorFractionDelta <= 0f || damperFractionDelta <= 0f)
                yield return "resonatorFractionDelta and damperFractionDelta must be positive";
            if (minManaToFire <= 0f) yield return "minManaToFire must be positive";
            if (baseDamage < 0f || damageScale <= 0f || damageExponent <= 0f || damageExponent >= 1f)
                yield return "baseDamage >= 0, damageScale > 0 and 0 < damageExponent < 1 (diminishing returns) are required";
            if (edgeDamageFactor <= 0f || edgeDamageFactor > 1f)
                yield return "edgeDamageFactor must lie inside (0, 1]";
            if (armorPenetration < 0f || buildingDamageFactor < 0f)
                yield return "armorPenetration and buildingDamageFactor must not be negative";
            if (aftermathArmorPenetrationFactor < 0f || aftermathArmorPenetrationFactor > 1f)
                yield return "aftermathArmorPenetrationFactor must lie inside [0, 1]";
            if (impactStaggerTicks < 0)
                yield return "impactStaggerTicks must not be negative";
            if (intraTierChargeProgress < 0f || intraTierChargeProgress > 1f)
                yield return "intraTierChargeProgress must lie inside [0, 1]";
            if (intraTierVfxProgress < 0f || intraTierVfxProgress > 1f)
                yield return "intraTierVfxProgress must lie inside [0, 1]";
            if (cooldownTicks < 0 || flightTicksLocal <= 0 || flightTicksCrossMap <= 0)
                yield return "cooldownTicks >= 0 and positive flightTicksLocal/flightTicksCrossMap are required";
            if (crossMapCoreCost <= 0f) yield return "crossMapCoreCost must be positive";
            if (chargeVfxDefName.NullOrEmpty() || impactVfxDefName.NullOrEmpty())
                yield return "chargeVfxDefName and impactVfxDefName are required";
            if (combatLogRules == null) yield return "combatLogRules is required";

            if (tiers == null || tiers.Count == 0)
            {
                yield return "at least one AstralCannonTier is required";
                yield break;
            }

            if (tiers[0].minMana > minManaToFire)
            {
                yield return "tiers[0].minMana must not exceed minManaToFire";
            }

            for (int i = 0; i < tiers.Count; i++)
            {
                foreach (string error in tiers[i].ConfigErrors(i))
                {
                    yield return error;
                }

                if (i > 0)
                {
                    if (tiers[i].minMana <= tiers[i - 1].minMana)
                        yield return "tiers[" + i + "].minMana must be strictly greater than previous tier";
                    if (tiers[i].radius < tiers[i - 1].radius)
                        yield return "tiers[" + i + "].radius must be non-decreasing";
                    if (tiers[i].chargeTicks < tiers[i - 1].chargeTicks)
                        yield return "tiers[" + i + "].chargeTicks must be non-decreasing";
                }
            }
        }
    }

    /// <summary>
    /// Siege superweapon controller on <see cref="Building_AstralWarpCannon"/>:
    ///   - Enforces one active cannon per <see cref="ManaNetwork"/> (conflict locks all active cannons on that net).
    ///   - Draws a resonator/damper-tuned percentage of the network's current stored mana (with a min threshold).
    ///   - Runs a power-scaled charging phase (higher mana -> longer, more intense charge animation) before
    ///     warping the payload to either a local cell or a cross-map <see cref="Thing_AstralBeacon"/>.
    ///   - Cross-map launches additionally consume loaded <c>WotF_StarlightWarpCore</c> fuel with no world-tile range limit.
    /// </summary>
    public sealed class CompAstralWarpCannon : ThingComp
    {
        internal ManaNetwork Network { get; set; }

        private bool charging;
        private int chargeStartTick;
        private int chargeTotalTicks;
        private int cooldownEndTick;

        // Locked shot snapshot persisted across saves while charging.
        private bool lockedIsCrossMap;
        private int lockedTargetMapId = -1;
        private IntVec3 lockedTargetCell = IntVec3.Invalid;
        private Thing_AstralBeacon lockedBeacon;
        private float lockedManaSpent;
        private float lockedDamage;
        private float lockedRadius;
        private int lockedTierIndex;
        private float lockedVfxIntensity;
        private float lockedPowerNormalized;
        private int lockedAftermathDurationTicks;
        private int lockedAftermathPulseIntervalTicks;
        private float lockedAftermathDamagePerPulse;

        private VfxHandle chargeVfx;

        public CompProperties_AstralWarpCannon Props => (CompProperties_AstralWarpCannon)props;

        public float LinkRadius => Props.linkRadius;

        public bool IsCharging => charging;

        public bool IsActiveOnNetwork => parent.Spawned && ManaSwitchUtility.IsSwitchedOn(parent);

        public CompRefuelable CoreLoader => parent.GetComp<CompRefuelable>();

        public float LoadedCores => CoreLoader?.Fuel ?? 0f;

        public bool HasNetworkConflict =>
            IsActiveOnNetwork && Network != null && AstralCannonRules.HasNetworkConflict(Network.ActiveCannonCount);

        public int CooldownRemainingTicks =>
            cooldownEndTick > Find.TickManager.TicksGame
                ? cooldownEndTick - Find.TickManager.TicksGame
                : 0;

        public float ChargeProgress
        {
            get
            {
                if (!charging || chargeTotalTicks <= 0)
                {
                    return 0f;
                }

                return Mathf.Clamp01((Find.TickManager.TicksGame - chargeStartTick) / (float)chargeTotalTicks);
            }
        }

        public int ChargeRemainingTicks =>
            charging ? Math.Max(0, chargeStartTick + chargeTotalTicks - Find.TickManager.TicksGame) : 0;

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            MapComponent_ManaNetwork.For(parent.Map)?.MarkDirty();
            if (respawningAfterLoad && charging)
            {
                StartChargeVisual();
            }
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            chargeVfx?.End();
            chargeVfx = null;
            charging = false;
            Network = null;
            base.PostDeSpawn(map, mode);
            MapComponent_ManaNetwork.For(map)?.MarkDirty();
        }

        public float CurrentDrawFraction(out int activeResonators, out int activeDampers)
        {
            activeResonators = Network?.ActiveResonatorCount ?? 0;
            activeDampers = Network?.ActiveDamperCount ?? 0;
            return AstralCannonRules.ComputeDrawFraction(
                Props.baseDrawFraction,
                Props.minDrawFraction,
                Props.maxDrawFraction,
                Props.resonatorFractionDelta,
                activeResonators,
                Props.damperFractionDelta,
                activeDampers);
        }

        public AstralShotEvaluation EvaluateCurrentShot()
        {
            float stored = Network?.Stored ?? 0f;
            float fraction = CurrentDrawFraction(out _, out _);
            return AstralCannonRules.EvaluateShot(
                stored,
                fraction,
                Props.minManaToFire,
                Props.baseDamage,
                Props.damageScale,
                Props.damageExponent,
                Props.intraTierChargeProgress,
                Props.intraTierVfxProgress,
                Props.tiers);
        }

        public bool CanStartFire(bool isCrossMap, out string reason, out AstralShotEvaluation evaluation)
        {
            evaluation = EvaluateCurrentShot();
            if (!parent.Spawned || parent.Map == null)
            {
                reason = "WotF_Cannon_NotReady".Translate();
                return false;
            }

            if (!ManaSwitchUtility.IsSwitchedOn(parent))
            {
                reason = "WotF_ManaSwitch_Off".Translate();
                return false;
            }

            if (Network == null)
            {
                reason = "WotF_Cannon_NoNetwork".Translate();
                return false;
            }

            if (HasNetworkConflict)
            {
                reason = "WotF_Cannon_NetworkConflict".Translate();
                return false;
            }

            if (charging)
            {
                float rem = ChargeRemainingTicks / (float)GenTicks.TicksPerRealSecond;
                reason = string.Format("WotF_Cannon_ChargingShort".Translate(), rem.ToString("0.#"));
                return false;
            }

            int cd = CooldownRemainingTicks;
            if (cd > 0)
            {
                float sec = cd / (float)GenTicks.TicksPerRealSecond;
                reason = string.Format("WotF_Cannon_OnCooldown".Translate(), sec.ToString("0.#"));
                return false;
            }

            if (isCrossMap && LoadedCores + 0.0001f < Props.crossMapCoreCost)
            {
                reason = string.Format("WotF_Cannon_NeedsCore".Translate(), Props.crossMapCoreCost.ToString("0"));
                return false;
            }

            if (!evaluation.CanFire)
            {
                reason = string.Format("WotF_Cannon_BelowMinMana".Translate(),
                    evaluation.ManaToSpend.ToString("0.#"),
                    Props.minManaToFire.ToString("0.#"));
                return false;
            }

            reason = null;
            return true;
        }

        public bool TryCommitLocalFire(IntVec3 targetCell, out string reason)
        {
            if (!CanStartFire(isCrossMap: false, out reason, out AstralShotEvaluation eval))
            {
                return false;
            }

            if (!targetCell.InBounds(parent.Map) || targetCell.Fogged(parent.Map))
            {
                reason = "WotF_Cannon_InvalidTarget".Translate();
                return false;
            }

            if (targetCell.DistanceTo(parent.Position) < Props.minRange)
            {
                reason = string.Format("WotF_Cannon_TooClose".Translate(), Props.minRange.ToString("0.#"));
                return false;
            }

            return CommitShot(parent.Map, targetCell, beacon: null, isCrossMap: false, eval, out reason);
        }

        public bool TryCommitBeaconFire(Thing_AstralBeacon beacon, out string reason)
        {
            if (beacon == null || !beacon.Spawned || beacon.IsExpired || beacon.Map == null)
            {
                reason = "WotF_Cannon_BeaconExpired".Translate();
                return false;
            }

            bool crossMap = beacon.Map != parent.Map;
            if (!CanStartFire(crossMap, out reason, out AstralShotEvaluation eval))
            {
                return false;
            }

            if (!crossMap && beacon.Position.DistanceTo(parent.Position) < Props.minRange)
            {
                reason = string.Format("WotF_Cannon_TooClose".Translate(), Props.minRange.ToString("0.#"));
                return false;
            }

            return CommitShot(beacon.Map, beacon.Position, beacon, crossMap, eval, out reason);
        }

        private bool CommitShot(
            Map targetMap,
            IntVec3 targetCell,
            Thing_AstralBeacon beacon,
            bool isCrossMap,
            AstralShotEvaluation eval,
            out string reason)
        {
            if (!Network.TryDraw(eval.ManaToSpend))
            {
                reason = string.Format("WotF_Cannon_BelowMinMana".Translate(),
                    Network.Stored.ToString("0.#"),
                    Props.minManaToFire.ToString("0.#"));
                return false;
            }

            if (isCrossMap)
            {
                CompRefuelable loader = CoreLoader;
                if (loader == null || loader.Fuel + 0.0001f < Props.crossMapCoreCost)
                {
                    Network.Add(eval.ManaToSpend);
                    reason = string.Format("WotF_Cannon_NeedsCore".Translate(), Props.crossMapCoreCost.ToString("0"));
                    return false;
                }

                loader.ConsumeFuel(Props.crossMapCoreCost);
            }

            charging = true;
            chargeStartTick = Find.TickManager.TicksGame;
            chargeTotalTicks = eval.ChargeTicks;

            lockedIsCrossMap = isCrossMap;
            lockedTargetMapId = targetMap.uniqueID;
            lockedTargetCell = targetCell;
            lockedBeacon = beacon;
            lockedManaSpent = eval.ManaToSpend;
            lockedDamage = eval.Damage;
            lockedRadius = eval.Radius;
            lockedTierIndex = eval.TierIndex;
            lockedVfxIntensity = eval.VfxIntensity;
            lockedPowerNormalized = eval.PowerNormalized;
            lockedAftermathDurationTicks = eval.AftermathDurationTicks;
            lockedAftermathPulseIntervalTicks = eval.AftermathPulseIntervalTicks;
            lockedAftermathDamagePerPulse = eval.AftermathDamagePerPulse;

            StartChargeVisual();

            WotfLog.Info(WotfLog.ModuleArtillery,
                "cannon " + parent.thingIDNumber + " charging (crossMap=" + isCrossMap
                + ", mana=" + eval.ManaToSpend.ToString("0.#")
                + ", draw=" + eval.DrawFraction.ToStringPercent()
                + ", tier=" + (eval.TierIndex + 1) + "/" + eval.TierCount
                + ", radius=" + eval.Radius.ToString("0.#")
                + ", dmg=" + eval.Damage.ToString("0.#")
                + ", chargeTicks=" + eval.ChargeTicks + ")");

            Messages.Message(
                string.Format("WotF_Cannon_ChargeStarted".Translate(),
                    (eval.TierIndex + 1).ToString(),
                    eval.ManaToSpend.ToString("0"),
                    (eval.ChargeTicks / (float)GenTicks.TicksPerRealSecond).ToString("0.#")),
                parent,
                MessageTypeDefOf.NeutralEvent,
                false);

            reason = null;
            return true;
        }

        private void StartChargeVisual()
        {
            if (!parent.Spawned || parent.Map == null || Props.chargeVfxDefName.NullOrEmpty())
            {
                return;
            }

            chargeVfx?.End();
            int elapsed = Math.Max(0, Find.TickManager.TicksGame - chargeStartTick);
            Vector3 targetPos = lockedIsCrossMap || !lockedTargetCell.IsValid
                ? parent.DrawPos + Vector3.forward * 4f
                : lockedTargetCell.ToVector3Shifted();

            chargeVfx = VfxService.Play(new VfxRequest
            {
                map = parent.Map,
                follow = parent,
                origin = parent.DrawPos,
                target = targetPos,
                width = lockedRadius * 2f,
                chargeTicks = chargeTotalTicks,
                initialElapsedTicks = elapsed,
                powerNormalized = lockedPowerNormalized,
                vfxIntensity = lockedVfxIntensity,
                powerTier = lockedTierIndex,
                theme = SpellDefs.Tuning?.defaultTheme,
                vfxDefName = Props.chargeVfxDefName
            });
        }

        public override void CompTick()
        {
            base.CompTick();
            if (!charging || !parent.Spawned)
            {
                return;
            }

            if (Find.TickManager.TicksGame >= chargeStartTick + chargeTotalTicks)
            {
                ReleaseShot();
            }
        }

        private void ReleaseShot()
        {
            charging = false;
            cooldownEndTick = Find.TickManager.TicksGame + Props.cooldownTicks;

            if (chargeVfx != null)
            {
                chargeVfx.Trigger(VfxStates.Release);
                chargeVfx = null;
            }

            Map targetMap = ResolveTargetMap();
            IntVec3 cell = lockedTargetCell;
            if (lockedBeacon != null && lockedBeacon.Spawned && !lockedBeacon.IsExpired && lockedBeacon.Map != null)
            {
                targetMap = lockedBeacon.Map;
                cell = lockedBeacon.Position;
            }

            if (targetMap == null || !cell.InBounds(targetMap))
            {
                WotfLog.Warning(WotfLog.ModuleArtillery,
                    "cannon " + parent.thingIDNumber + " launched, but target map " + lockedTargetMapId + " is gone; shot dissipated");
                ClearLockedTarget();
                return;
            }

            ThingDef strikeDef = DefDatabase<ThingDef>.GetNamedSilentFail(Thing_AstralStrike.ThingDefName);
            if (strikeDef == null)
            {
                WotfLog.Error(WotfLog.ModuleArtillery, "missing ThingDef " + Thing_AstralStrike.ThingDefName);
                ClearLockedTarget();
                return;
            }

            var eval = new AstralShotEvaluation(
                canFire: true,
                storedMana: lockedManaSpent,
                drawFraction: 1f,
                manaToSpend: lockedManaSpent,
                manaShortfall: 0f,
                damage: lockedDamage,
                radius: lockedRadius,
                tierIndex: lockedTierIndex,
                tierCount: Props.tiers.Count,
                chargeTicks: chargeTotalTicks,
                vfxIntensity: lockedVfxIntensity,
                powerNormalized: lockedPowerNormalized,
                aftermathDurationTicks: lockedAftermathDurationTicks,
                aftermathPulseIntervalTicks: lockedAftermathPulseIntervalTicks,
                aftermathDamagePerPulse: lockedAftermathDamagePerPulse,
                nextTierManaNeeded: 0f);

            int flightTicks = lockedIsCrossMap ? Props.flightTicksCrossMap : Props.flightTicksLocal;
            var strike = (Thing_AstralStrike)ThingMaker.MakeThing(strikeDef);
            strike.Configure(
                parent,
                lockedBeacon,
                Props.combatLogRules,
                Props.impactVfxDefName,
                eval,
                Props.edgeDamageFactor,
                Props.armorPenetration,
                Props.aftermathArmorPenetrationFactor,
                Props.buildingDamageFactor,
                Props.impactStaggerTicks,
                flightTicks,
                lockedIsCrossMap);
            GenSpawn.Spawn(strike, cell, targetMap);

            WotfLog.Info(WotfLog.ModuleArtillery,
                "cannon " + parent.thingIDNumber + " launched strike to " + cell
                + " on map " + (targetMap.Parent?.Label ?? targetMap.uniqueID.ToString())
                + " (flightTicks=" + flightTicks + ")");

            ClearLockedTarget();
        }

        private Map ResolveTargetMap()
        {
            if (!lockedIsCrossMap)
            {
                return parent.Map;
            }

            if (Find.Maps == null)
            {
                return null;
            }

            for (int i = 0; i < Find.Maps.Count; i++)
            {
                if (Find.Maps[i].uniqueID == lockedTargetMapId)
                {
                    return Find.Maps[i];
                }
            }

            return null;
        }

        private void ClearLockedTarget()
        {
            lockedBeacon = null;
            lockedTargetMapId = -1;
            lockedTargetCell = IntVec3.Invalid;
        }

        public override string CompInspectStringExtra()
        {
            var lines = new List<string>();
            if (!ManaSwitchUtility.IsSwitchedOn(parent))
            {
                lines.Add("WotF_ManaSwitch_Off".Translate());
            }
            else if (Network == null)
            {
                lines.Add("WotF_Cannon_NoNetwork".Translate());
            }
            else if (HasNetworkConflict)
            {
                lines.Add("WotF_Cannon_NetworkConflict".Translate());
            }
            else if (charging)
            {
                float rem = ChargeRemainingTicks / (float)GenTicks.TicksPerRealSecond;
                lines.Add(string.Format("WotF_Cannon_InspectCharging".Translate(),
                    ChargeProgress.ToStringPercent(),
                    (lockedTierIndex + 1).ToString(),
                    rem.ToString("0.#")));
            }
            else
            {
                int cd = CooldownRemainingTicks;
                if (cd > 0)
                {
                    float sec = cd / (float)GenTicks.TicksPerRealSecond;
                    lines.Add(string.Format("WotF_Cannon_OnCooldown".Translate(), sec.ToString("0.#")));
                }

                float fraction = CurrentDrawFraction(out int resonators, out int dampers);
                AstralShotEvaluation eval = EvaluateCurrentShot();
                lines.Add(string.Format("WotF_Cannon_InspectDraw".Translate(),
                    fraction.ToStringPercent(),
                    resonators.ToString(),
                    dampers.ToString(),
                    Network.Stored.ToString("0")));

                if (eval.CanFire)
                {
                    lines.Add(string.Format("WotF_Cannon_InspectReady".Translate(),
                        eval.ManaToSpend.ToString("0"),
                        eval.Damage.ToString("0"),
                        eval.Radius.ToString("0.#"),
                        (eval.TierIndex + 1).ToString(),
                        eval.TierCount.ToString(),
                        (eval.ChargeTicks / (float)GenTicks.TicksPerRealSecond).ToString("0.#")));
                    if (eval.NextTierManaNeeded > 0.5f)
                    {
                        lines.Add(string.Format("WotF_Cannon_InspectNextTier".Translate(),
                            (eval.TierIndex + 2).ToString(),
                            eval.NextTierManaNeeded.ToString("0")));
                    }
                }
                else
                {
                    lines.Add(string.Format("WotF_Cannon_BelowMinMana".Translate(),
                        eval.ManaToSpend.ToString("0.#"),
                        Props.minManaToFire.ToString("0.#")));
                }
            }

            if (CoreLoader != null)
            {
                lines.Add(string.Format("WotF_Cannon_InspectCores".Translate(),
                    Mathf.FloorToInt(CoreLoader.Fuel).ToString(),
                    Mathf.FloorToInt(CoreLoader.Props.fuelCapacity).ToString()));
            }

            return string.Join("\n", lines);
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref charging, "charging");
            Scribe_Values.Look(ref chargeStartTick, "chargeStartTick");
            Scribe_Values.Look(ref chargeTotalTicks, "chargeTotalTicks");
            Scribe_Values.Look(ref cooldownEndTick, "cooldownEndTick");
            Scribe_Values.Look(ref lockedIsCrossMap, "lockedIsCrossMap");
            Scribe_Values.Look(ref lockedTargetMapId, "lockedTargetMapId", -1);
            Scribe_Values.Look(ref lockedTargetCell, "lockedTargetCell", IntVec3.Invalid);
            Scribe_References.Look(ref lockedBeacon, "lockedBeacon");
            Scribe_Values.Look(ref lockedManaSpent, "lockedManaSpent");
            Scribe_Values.Look(ref lockedDamage, "lockedDamage");
            Scribe_Values.Look(ref lockedRadius, "lockedRadius");
            Scribe_Values.Look(ref lockedTierIndex, "lockedTierIndex");
            Scribe_Values.Look(ref lockedVfxIntensity, "lockedVfxIntensity");
            Scribe_Values.Look(ref lockedPowerNormalized, "lockedPowerNormalized");
            Scribe_Values.Look(ref lockedAftermathDurationTicks, "lockedAftermathDurationTicks");
            Scribe_Values.Look(ref lockedAftermathPulseIntervalTicks, "lockedAftermathPulseIntervalTicks", 60);
            Scribe_Values.Look(ref lockedAftermathDamagePerPulse, "lockedAftermathDamagePerPulse");
        }
    }

    [StaticConstructorOnStartup]
    public sealed class Building_AstralWarpCannon : Building
    {
        private static readonly Texture2D LocalFireIcon =
            ContentFinder<Texture2D>.Get("Spellbook/Glyphs/WotF_Effect_Explosion");

        private static readonly Texture2D CrossMapFireIcon =
            ContentFinder<Texture2D>.Get("Spellbook/Glyphs/WotF_Effect_Hex");

        public CompAstralWarpCannon CannonComp => GetComp<CompAstralWarpCannon>();

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (Faction != Faction.OfPlayer)
            {
                yield break;
            }

            CompAstralWarpCannon comp = CannonComp;
            if (comp == null)
            {
                yield break;
            }

            var localCmd = new Command_Action
            {
                defaultLabel = "WotF_Cannon_FireLocal".Translate(),
                defaultDesc = "WotF_Cannon_FireLocalDesc".Translate(),
                icon = LocalFireIcon,
                action = () => BeginLocalTargeting(comp)
            };
            if (!comp.CanStartFire(isCrossMap: false, out string localReason, out _))
            {
                localCmd.Disable(localReason);
            }

            yield return localCmd;

            var crossCmd = new Command_Action
            {
                defaultLabel = "WotF_Cannon_FireCrossMap".Translate(),
                defaultDesc = "WotF_Cannon_FireCrossMapDesc".Translate(),
                icon = CrossMapFireIcon,
                action = () => OpenCrossMapMenu(comp)
            };
            if (!comp.CanStartFire(isCrossMap: true, out string crossReason, out _))
            {
                crossCmd.Disable(crossReason);
            }

            yield return crossCmd;
        }

        private void BeginLocalTargeting(CompAstralWarpCannon comp)
        {
            if (!comp.CanStartFire(isCrossMap: false, out string reason, out AstralShotEvaluation preview))
            {
                Messages.Message(reason, this, MessageTypeDefOf.RejectInput, false);
                return;
            }

            var targetParams = new TargetingParameters
            {
                canTargetLocations = true,
                canTargetPawns = true,
                canTargetBuildings = true,
                canTargetItems = false
            };

            Find.Targeter.BeginTargeting(
                targetParams,
                action: target =>
                {
                    bool ok;
                    string failReason;
                    if (target.Thing is Thing_AstralBeacon beacon)
                    {
                        ok = comp.TryCommitBeaconFire(beacon, out failReason);
                    }
                    else
                    {
                        ok = comp.TryCommitLocalFire(target.Cell, out failReason);
                    }

                    if (!ok && !failReason.NullOrEmpty())
                    {
                        Messages.Message(failReason, this, MessageTypeDefOf.RejectInput, false);
                    }
                },
                highlightAction: target =>
                {
                    if (target.IsValid && target.Cell.InBounds(Map))
                    {
                        GenDraw.DrawRadiusRing(target.Cell, preview.Radius, Color.cyan);
                    }
                },
                targetValidator: target =>
                    target.IsValid && target.Cell.InBounds(Map) && !target.Cell.Fogged(Map)
                    && target.Cell.DistanceTo(Position) >= comp.Props.minRange,
                caster: null,
                actionWhenFinished: null,
                mouseAttachment: LocalFireIcon,
                playSoundOnAction: true,
                onGuiAction: null,
                onUpdateAction: _ =>
                {
                    if (comp.Props.minRange > 0f)
                    {
                        GenDraw.DrawRadiusRing(Position, comp.Props.minRange, Color.yellow);
                    }
                });
        }

        private void OpenCrossMapMenu(CompAstralWarpCannon comp)
        {
            List<Thing_AstralBeacon> beacons = AstralBeaconRegistry.AllActiveBeacons(Faction, excludeMap: Map);
            var options = new List<FloatMenuOption>();
            if (beacons.Count == 0)
            {
                options.Add(new FloatMenuOption("WotF_Cannon_NoCrossMapBeacons".Translate(), null));
            }
            else
            {
                for (int i = 0; i < beacons.Count; i++)
                {
                    Thing_AstralBeacon targetBeacon = beacons[i];
                    options.Add(new FloatMenuOption(targetBeacon.SummaryLabel(), () =>
                    {
                        if (!comp.TryCommitBeaconFire(targetBeacon, out string failReason) && !failReason.NullOrEmpty())
                        {
                            Messages.Message(failReason, this, MessageTypeDefOf.RejectInput, false);
                        }
                    }));
                }
            }

            Find.WindowStack.Add(new FloatMenu(options));
        }

        public override void DrawExtraSelectionOverlays()
        {
            base.DrawExtraSelectionOverlays();
            CompAstralWarpCannon comp = CannonComp;
            if (comp == null)
            {
                return;
            }

            if (comp.Props.minRange > 0f)
            {
                GenDraw.DrawRadiusRing(Position, comp.Props.minRange, Color.yellow);
            }

            PlaceWorker_ManaNetwork.DrawConnections(def, Position, Map, this, drawRadius: false);
        }
    }

    /// <summary>Builds the one-click call-in menu shown directly on an active <see cref="Thing_AstralBeacon"/>.</summary>
    public static class AstralCannonStrikeMenu
    {
        public static List<FloatMenuOption> BuildCannonOptionsForBeacon(Thing_AstralBeacon beacon)
        {
            var options = new List<FloatMenuOption>();
            if (beacon == null || !beacon.Spawned || beacon.IsExpired || Find.Maps == null)
            {
                options.Add(new FloatMenuOption("WotF_Cannon_BeaconExpired".Translate(), null));
                return options;
            }

            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map map = Find.Maps[i];
                if (map == null)
                {
                    continue;
                }

                List<Building> buildings = map.listerBuildings.allBuildingsColonist;
                for (int j = 0; j < buildings.Count; j++)
                {
                    CompAstralWarpCannon cannon = buildings[j].TryGetComp<CompAstralWarpCannon>();
                    if (cannon == null || !cannon.parent.Spawned)
                    {
                        continue;
                    }

                    bool crossMap = map != beacon.Map;
                    string homeLabel = map.Parent?.LabelCap ?? "WotF_Cannon_UnknownMap".Translate().ToString();
                    bool ready = cannon.CanStartFire(crossMap, out string reason, out AstralShotEvaluation eval);
                    if (ready && !crossMap && beacon.Position.DistanceTo(cannon.parent.Position) < cannon.Props.minRange)
                    {
                        ready = false;
                        reason = string.Format("WotF_Cannon_TooClose".Translate(), cannon.Props.minRange.ToString("0.#"));
                    }

                    string modeTag = crossMap
                        ? "WotF_Cannon_ModeCrossMap".Translate().ToString()
                        : "WotF_Cannon_ModeLocal".Translate().ToString();

                    if (ready)
                    {
                        string label = string.Format("WotF_Beacon_CannonOptionReady".Translate(),
                            homeLabel,
                            modeTag,
                            eval.ManaToSpend.ToString("0"),
                            eval.Damage.ToString("0"),
                            eval.Radius.ToString("0.#"),
                            (eval.TierIndex + 1).ToString());
                        CompAstralWarpCannon capturedCannon = cannon;
                        options.Add(new FloatMenuOption(label, () =>
                        {
                            if (!capturedCannon.TryCommitBeaconFire(beacon, out string failReason) && !failReason.NullOrEmpty())
                            {
                                Messages.Message(failReason, capturedCannon.parent, MessageTypeDefOf.RejectInput, false);
                            }
                        }));
                    }
                    else
                    {
                        string label = string.Format("WotF_Beacon_CannonOptionDisabled".Translate(),
                            homeLabel, modeTag, reason);
                        options.Add(new FloatMenuOption(label, null));
                    }
                }
            }

            if (options.Count == 0)
            {
                options.Add(new FloatMenuOption("WotF_Beacon_NoCannons".Translate(), null));
            }

            return options;
        }
    }

    /// <summary>
    /// Enforces one Astral Warp Cannon per mana network during placement and previews its minimum safe range.
    /// </summary>
    public sealed class PlaceWorker_AstralWarpCannon : PlaceWorker
    {
        public override AcceptanceReport AllowsPlacing(
            BuildableDef checkingDef,
            IntVec3 loc,
            Rot4 rot,
            Map map,
            Thing thingToIgnore = null,
            Thing thing = null)
        {
            if (!(checkingDef is ThingDef thingDef) || map == null)
            {
                return true;
            }

            CompProperties_AstralWarpCannon props = thingDef.GetCompProperties<CompProperties_AstralWarpCannon>();
            if (props == null)
            {
                return true;
            }

            MapComponent_ManaNetwork graph = MapComponent_ManaNetwork.For(map);
            ManaNetwork targetNetwork = graph?.NetworkNear(loc, props.linkRadius);
            if (targetNetwork == null)
            {
                return true;
            }

            for (int i = 0; i < targetNetwork.cannons.Count; i++)
            {
                if (targetNetwork.cannons[i].parent != thingToIgnore)
                {
                    return "WotF_Cannon_OnePerNetwork".Translate();
                }
            }

            // Also prevent placing two blueprints/frames of the cannon onto the same mana network.
            foreach (Thing candidate in map.listerThings.ThingsInGroup(ThingRequestGroup.Blueprint))
            {
                if (candidate == thingToIgnore || candidate.def.entityDefToBuild != thingDef)
                {
                    continue;
                }

                if (graph.NetworkNear(candidate.Position, props.linkRadius) == targetNetwork)
                {
                    return "WotF_Cannon_OnePerNetwork".Translate();
                }
            }

            foreach (Thing candidate in map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingFrame))
            {
                if (candidate == thingToIgnore || candidate.def.entityDefToBuild != thingDef)
                {
                    continue;
                }

                if (graph.NetworkNear(candidate.Position, props.linkRadius) == targetNetwork)
                {
                    return "WotF_Cannon_OnePerNetwork".Translate();
                }
            }

            return true;
        }

        public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing thing = null)
        {
            CompProperties_AstralWarpCannon props = def.GetCompProperties<CompProperties_AstralWarpCannon>();
            if (props != null && props.minRange > 0f)
            {
                GenDraw.DrawRadiusRing(center, props.minRange, Color.yellow);
            }
        }
    }
}
