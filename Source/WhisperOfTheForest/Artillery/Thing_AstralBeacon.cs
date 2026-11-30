using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using WhisperOfTheForest.Spells;
using WhisperOfTheForest.Vfx;

namespace WhisperOfTheForest.Artillery
{
    public enum AstralBeaconSource
    {
        Hex,
        Designator
    }

    /// <summary>
    /// Active artillery lock-on beacon placed on a map by either the Hex spell or the Starlight
    /// Designator. Tracks a living pawn when attached to one (falling back to the last cell if the
    /// pawn dies or leaves), renders a RimLumen lock-on pillar, and exposes a one-click call-in gizmo
    /// so the player can trigger any ready home-base cannon without switching maps.
    /// </summary>
    [StaticConstructorOnStartup]
    public sealed class Thing_AstralBeacon : ThingWithComps
    {
        public const string ThingDefName = "WotF_AstralBeacon";
        public const string VfxDefName = "WotF_Vfx_AstralBeacon";

        private static readonly Texture2D CallStrikeIcon =
            ContentFinder<Texture2D>.Get("Spellbook/Glyphs/WotF_Effect_Hex");

        private AstralBeaconSource source;
        private Pawn trackedPawn;
        private int expiresTick;
        private Faction issuerFaction;
        private VfxHandle vfx;

        public AstralBeaconSource Source => source;

        public Pawn TrackedPawn => trackedPawn;

        public Faction IssuerFaction => issuerFaction;

        public int RemainingTicks => Math.Max(0, expiresTick - Find.TickManager.TicksGame);

        public bool IsExpired => Find.TickManager.TicksGame >= expiresTick;

        public void Configure(
            AstralBeaconSource source,
            Pawn trackedPawn,
            int lifetimeTicks,
            Faction issuerFaction)
        {
            this.source = source;
            this.trackedPawn = trackedPawn;
            expiresTick = Find.TickManager.TicksGame + Math.Max(1, lifetimeTicks);
            this.issuerFaction = issuerFaction;
        }

        public void Refresh(AstralBeaconSource newSource, int lifetimeTicks)
        {
            if (newSource == AstralBeaconSource.Designator)
            {
                source = newSource;
            }

            int candidate = Find.TickManager.TicksGame + Math.Max(1, lifetimeTicks);
            if (candidate > expiresTick)
            {
                expiresTick = candidate;
            }
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            vfx = VfxService.Play(new VfxRequest
            {
                map = map,
                follow = this,
                origin = DrawPos,
                vfxDefName = VfxDefName,
                theme = SpellDefs.Tuning?.defaultTheme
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

            if (IsExpired)
            {
                Destroy();
                return;
            }

            if (trackedPawn != null)
            {
                if (trackedPawn.Destroyed || trackedPawn.Dead || !trackedPawn.Spawned || trackedPawn.Map != Map)
                {
                    trackedPawn = null;
                }
                else if (trackedPawn.Position != Position && trackedPawn.Position.InBounds(Map))
                {
                    Position = trackedPawn.Position;
                }
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }

            if (issuerFaction != Faction.OfPlayer)
            {
                yield break;
            }

            yield return new Command_Action
            {
                defaultLabel = "WotF_Beacon_CallStrike".Translate(),
                defaultDesc = "WotF_Beacon_CallStrikeDesc".Translate(),
                icon = CallStrikeIcon,
                action = OpenCannonMenu
            };
        }

        private void OpenCannonMenu()
        {
            List<FloatMenuOption> options = AstralCannonStrikeMenu.BuildCannonOptionsForBeacon(this);
            Find.WindowStack.Add(new FloatMenu(options));
        }

        public override string GetInspectString()
        {
            string sourceLabel = source == AstralBeaconSource.Designator
                ? "WotF_Beacon_SourceDesignator".Translate()
                : "WotF_Beacon_SourceHex".Translate();
            float seconds = RemainingTicks / (float)GenTicks.TicksPerRealSecond;
            string line = string.Format("WotF_Beacon_Inspect".Translate(), sourceLabel, seconds.ToString("0.#"));
            if (trackedPawn != null)
            {
                line += "\n" + string.Format("WotF_Beacon_Tracking".Translate(), trackedPawn.LabelShortCap);
            }

            return line;
        }

        public string SummaryLabel()
        {
            string mapName = Map?.Parent?.LabelCap ?? "WotF_Cannon_UnknownMap".Translate().ToString();
            string src = source == AstralBeaconSource.Designator
                ? "WotF_Beacon_SourceDesignator".Translate().ToString()
                : "WotF_Beacon_SourceHex".Translate().ToString();
            string targetDesc = trackedPawn != null ? trackedPawn.LabelShortCap : Position.ToString();
            float seconds = RemainingTicks / (float)GenTicks.TicksPerRealSecond;
            return string.Format("WotF_Beacon_MenuEntry".Translate(), mapName, src, targetDesc, seconds.ToString("0"));
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref source, "beaconSource", AstralBeaconSource.Hex);
            Scribe_References.Look(ref trackedPawn, "trackedPawn");
            Scribe_Values.Look(ref expiresTick, "expiresTick");
            Scribe_References.Look(ref issuerFaction, "issuerFaction");
        }
    }

    /// <summary>Finds and spawns active artillery beacons across all currently loaded maps.</summary>
    public static class AstralBeaconRegistry
    {
        public static Thing_AstralBeacon SpawnOrRefreshBeacon(
            Map map,
            IntVec3 cell,
            Pawn trackedPawn,
            int lifetimeTicks,
            AstralBeaconSource source,
            Faction faction)
        {
            if (map == null || !cell.InBounds(map) || lifetimeTicks <= 0)
            {
                return null;
            }

            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(Thing_AstralBeacon.ThingDefName);
            if (def == null)
            {
                WotfLog.Error(WotfLog.ModuleArtillery, "missing ThingDef " + Thing_AstralBeacon.ThingDefName);
                return null;
            }

            foreach (Thing existing in map.listerThings.ThingsOfDef(def))
            {
                if (!(existing is Thing_AstralBeacon beacon) || !beacon.Spawned || beacon.IsExpired)
                {
                    continue;
                }

                if (beacon.IssuerFaction != faction)
                {
                    continue;
                }

                bool sameTarget = trackedPawn != null
                    ? beacon.TrackedPawn == trackedPawn
                    : beacon.TrackedPawn == null && beacon.Position == cell;
                if (sameTarget)
                {
                    beacon.Refresh(source, lifetimeTicks);
                    return beacon;
                }
            }

            var created = (Thing_AstralBeacon)ThingMaker.MakeThing(def);
            created.Configure(source, trackedPawn, lifetimeTicks, faction);
            IntVec3 spawnCell = trackedPawn != null && trackedPawn.Spawned && trackedPawn.Map == map
                ? trackedPawn.Position
                : cell;
            GenSpawn.Spawn(created, spawnCell, map);
            WotfLog.Info(WotfLog.ModuleArtillery,
                "spawned " + source + " beacon at " + spawnCell + " on map " + (map.Parent?.Label ?? map.uniqueID.ToString())
                + " for " + (lifetimeTicks / (float)GenTicks.TicksPerRealSecond).ToString("0.#") + "s");
            return created;
        }

        public static List<Thing_AstralBeacon> AllActiveBeacons(Faction faction, Map excludeMap = null)
        {
            var result = new List<Thing_AstralBeacon>();
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(Thing_AstralBeacon.ThingDefName);
            if (def == null || Find.Maps == null)
            {
                return result;
            }

            for (int i = 0; i < Find.Maps.Count; i++)
            {
                Map map = Find.Maps[i];
                if (map == null || map == excludeMap)
                {
                    continue;
                }

                List<Thing> things = map.listerThings.ThingsOfDef(def);
                for (int j = 0; j < things.Count; j++)
                {
                    if (things[j] is Thing_AstralBeacon beacon && beacon.Spawned && !beacon.IsExpired
                        && beacon.IssuerFaction == faction)
                    {
                        result.Add(beacon);
                    }
                }
            }

            return result;
        }
    }
}
