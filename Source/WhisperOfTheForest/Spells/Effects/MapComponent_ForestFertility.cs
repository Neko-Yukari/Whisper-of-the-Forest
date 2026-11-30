using System.Collections.Generic;
using RimWorld;
using Verse;

namespace WhisperOfTheForest.Spells
{
    /// <summary>One cell that grows faster until a tick, with the multiplier the spell froze.</summary>
    public class FertilityBoost : IExposable
    {
        public IntVec3 cell;
        public int untilTick;
        public float factor;

        public void ExposeData()
        {
            Scribe_Values.Look(ref cell, "cell");
            Scribe_Values.Look(ref untilTick, "untilTick", 0);
            Scribe_Values.Look(ref factor, "factor", 1f);
        }
    }

    /// <summary>
    /// The Grow effect's lasting half: cells of soil that keep a higher growth rate for a while.
    /// Nothing here is a value - the spell sends the multiplier and the end tick it froze from the
    /// glyph Def, and this component only owns the map-wide registry and its save data.
    ///
    /// <see cref="Patch_Plant_GrowthRate"/> reads <see cref="FactorAt"/>, so the boost goes through
    /// the vanilla growth rate instead of touching a plant's growth field.
    /// </summary>
    public class MapComponent_ForestFertility : MapComponent
    {
        private const int PruneIntervalTicks = 250;

        private static readonly Dictionary<int, MapComponent_ForestFertility> activeMaps =
            new Dictionary<int, MapComponent_ForestFertility>();

        private List<FertilityBoost> boosts = new List<FertilityBoost>();
        private readonly Dictionary<IntVec3, List<FertilityBoost>> byCell =
            new Dictionary<IntVec3, List<FertilityBoost>>();

        public MapComponent_ForestFertility(Map map) : base(map)
        {
        }

        internal static bool HasAnyActiveBoosts => activeMaps.Count > 0;

        /// <summary>Registers (or extends) one cell. Values come from the compiled spell step.</summary>
        public static void Register(Map map, IntVec3 cell, int durationTicks, float factor)
        {
            if (map == null || factor <= 1f || !GenGrid.InBounds(cell, map))
            {
                return;
            }

            MapComponent_ForestFertility component = map.GetComponent<MapComponent_ForestFertility>();
            if (component == null)
            {
                return;
            }

            component.Add(cell, Find.TickManager.TicksGame + durationTicks, factor);
        }

        /// <summary>Combined multiplier on that cell right now; 1 when nothing is boosted.</summary>
        public static float FactorAt(Map map, IntVec3 cell)
        {
            if (activeMaps.Count == 0 || map == null)
            {
                return 1f;
            }

            if (!activeMaps.TryGetValue(map.uniqueID, out MapComponent_ForestFertility component)
                || !ReferenceEquals(component.map, map))
            {
                return 1f;
            }

            return component.Factor(cell, Find.TickManager.TicksGame);
        }

        private void Add(IntVec3 cell, int untilTick, float factor)
        {
            if (boosts == null)
            {
                boosts = new List<FertilityBoost>();
            }

            var boost = new FertilityBoost { cell = cell, untilTick = untilTick, factor = factor };
            boosts.Add(boost);
            IndexBoost(boost);
            SyncActiveMap();
        }

        private float Factor(IntVec3 cell, int now)
        {
            if (byCell.Count == 0 || !byCell.TryGetValue(cell, out List<FertilityBoost> cellBoosts))
            {
                return 1f;
            }

            float factor = 1f;
            for (int i = 0; i < cellBoosts.Count; i++)
            {
                FertilityBoost boost = cellBoosts[i];
                if (boost != null && boost.untilTick > now)
                {
                    factor *= boost.factor;
                }
            }

            return factor;
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            PruneStaleActiveMaps();
            RebuildIndex();
        }

        public override void MapRemoved()
        {
            base.MapRemoved();
            byCell.Clear();
            UnregisterActiveMap();
        }

        public override void MapComponentTick()
        {
            base.MapComponentTick();
            if (boosts == null || boosts.Count == 0 || Find.TickManager.TicksGame % PruneIntervalTicks != 0)
            {
                return;
            }

            int now = Find.TickManager.TicksGame;
            bool removedAny = false;
            for (int i = boosts.Count - 1; i >= 0; i--)
            {
                if (boosts[i] == null || boosts[i].untilTick <= now)
                {
                    boosts.RemoveAt(i);
                    removedAny = true;
                }
            }

            if (removedAny)
            {
                RebuildIndex();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref boosts, "fertilityBoosts", LookMode.Deep);

            if (boosts == null)
            {
                boosts = new List<FertilityBoost>();
            }

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                RebuildIndex();
            }
        }

        private void IndexBoost(FertilityBoost boost)
        {
            if (!byCell.TryGetValue(boost.cell, out List<FertilityBoost> cellBoosts))
            {
                cellBoosts = new List<FertilityBoost>(1);
                byCell[boost.cell] = cellBoosts;
            }

            cellBoosts.Add(boost);
        }

        private void RebuildIndex()
        {
            byCell.Clear();
            if (boosts != null)
            {
                for (int i = 0; i < boosts.Count; i++)
                {
                    FertilityBoost boost = boosts[i];
                    if (boost != null)
                    {
                        IndexBoost(boost);
                    }
                }
            }

            SyncActiveMap();
        }

        private void SyncActiveMap()
        {
            if (map == null)
            {
                return;
            }

            if (byCell.Count > 0)
            {
                activeMaps[map.uniqueID] = this;
            }
            else
            {
                UnregisterActiveMap();
            }
        }

        private void UnregisterActiveMap()
        {
            if (map != null
                && activeMaps.TryGetValue(map.uniqueID, out MapComponent_ForestFertility current)
                && ReferenceEquals(current, this))
            {
                activeMaps.Remove(map.uniqueID);
            }
        }

        private static void PruneStaleActiveMaps()
        {
            if (activeMaps.Count == 0)
            {
                return;
            }

            List<Map> loadedMaps = Find.Maps;
            if (loadedMaps == null || loadedMaps.Count == 0)
            {
                activeMaps.Clear();
                return;
            }

            List<int> staleKeys = null;
            foreach (KeyValuePair<int, MapComponent_ForestFertility> entry in activeMaps)
            {
                if (entry.Value?.map == null || !loadedMaps.Contains(entry.Value.map))
                {
                    if (staleKeys == null)
                    {
                        staleKeys = new List<int>();
                    }

                    staleKeys.Add(entry.Key);
                }
            }

            if (staleKeys != null)
            {
                for (int i = 0; i < staleKeys.Count; i++)
                {
                    activeMaps.Remove(staleKeys[i]);
                }
            }
        }
    }

    /// <summary>
    /// Grows plants faster on a boosted cell by scaling the vanilla growth rate. A zero rate (blighted,
    /// out of season, no light) stays zero: the patch never creates growth where the game decided
    /// none is possible.
    /// </summary>
    [HarmonyLib.HarmonyPatch(typeof(Plant), "get_GrowthRate")]
    internal static class Patch_Plant_GrowthRate
    {
        private static void Postfix(Plant __instance, ref float __result)
        {
            if (!MapComponent_ForestFertility.HasAnyActiveBoosts || __result <= 0f || __instance == null || !__instance.Spawned)
            {
                return;
            }

            __result *= MapComponent_ForestFertility.FactorAt(__instance.Map, __instance.Position);
        }
    }
}
