using System;
using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI.Group;
using WhisperOfTheForest.Artillery;
using WhisperOfTheForest.Equipment;
using WhisperOfTheForest.Mana;
using WhisperOfTheForest.Race;
using WhisperOfTheForest.Rituals;
using WhisperOfTheForest.Spells;

namespace WhisperOfTheForest.DevTools
{
    /// <summary>
    /// Dev-mode-only debug actions for setting up ritual and spell testbeds in one click.
    /// </summary>
    public static class DebugActions_Testbed
    {
        private const string Category = "Whisper of the Forest";
        private const float DefaultManaLinkRadius = 12.9f;

        private static readonly (string Name, string[] Glyphs)[] DamageSpellPresets =
        {
            ("Arcane Missile", new[] { "WotF_Form_Projectile", "WotF_Effect_Harm" }),
            ("Lightning", new[] { "WotF_Form_Projectile", "WotF_Effect_Lightning" }),
            ("Explosion", new[] { "WotF_Form_Projectile", "WotF_Effect_Explosion" }),
            ("Pierce", new[] { "WotF_Form_Projectile", "WotF_Augment_Pierce", "WotF_Effect_Harm" }),
            ("Cold Snap", new[] { "WotF_Form_Projectile", "WotF_Effect_Freeze", "WotF_Effect_ColdSnap" }),
            ("Railgun", new[] { "WotF_Form_Railgun" }),
            ("Flame Tornado", new[] { "WotF_Super_Tornado" })
        };

        [DebugAction(Category, "Spawn T3 ritual testbed", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnT3RitualTestbed()
        {
            Map map = Find.CurrentMap;
            IntVec3 center = UI.MouseCell();
            if (map == null || !center.InBounds(map))
            {
                return;
            }

            ThingDef altarDef = DefDatabase<ThingDef>.GetNamed("WotF_RitualAltar_Starlight");
            Thing altar = SpawnBuilding(altarDef, center, map);
            if (altar == null)
            {
                WotfLog.Warning("DevTools", $"Failed to spawn {altarDef.defName} at {center}.");
                return;
            }

            // Star 7x7 ring covers SkyWrath & Thunderstorm; Green 5x5 ring covers ClearSky.
            PlaceChalkRing(map, center, 7, DefDatabase<ThingDef>.GetNamed("WotF_ChalkMark_Star"));
            PlaceChalkRing(map, center, 5, DefDatabase<ThingDef>.GetNamed("WotF_ChalkMark_Green"));

            Thing node = SpawnManaCluster(map, center);
            if (node != null)
            {
                MapComponent_ManaNetwork manaComp = MapComponent_ManaNetwork.For(map);
                manaComp?.MarkDirty();
                ManaNetwork network = manaComp?.NetworkNear(node.Position, DefaultManaLinkRadius);
                network?.Add(network.Capacity);
            }

            // SkyWrath requires minParticipants=1 (1 host + 1 helper), so spawn 2 max-bloodline elf colonists.
            int spawnedCasters = SpawnElfCasters(map, center, 2);
            WotfLog.Info("DevTools", $"Spawned T3 ritual testbed at {center} with {spawnedCasters} elf casters.");
            Messages.Message("T3 ritual testbed ready.", altar, MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Spawn test enemies (3)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnTestEnemies()
        {
            Map map = Find.CurrentMap;
            IntVec3 center = UI.MouseCell();
            if (map == null || !center.InBounds(map))
            {
                return;
            }

            List<Pawn> spawned = SpawnEnemySquad(map, center, 3, out Faction faction);
            if (spawned.Count > 0)
            {
                WotfLog.Info("DevTools", $"Spawned {spawned.Count} test enemies ({faction.Name}) at {center}.");
                Messages.Message($"Spawned {spawned.Count} test enemies.", spawned[0], MessageTypeDefOf.NeutralEvent, false);
            }
        }

        [DebugAction(Category, "Spawn cross-map cannon demo", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnCrossMapCannonDemo()
        {
            Map homeMap = Find.CurrentMap;
            IntVec3 center = UI.MouseCell();
            if (homeMap == null || !center.InBounds(homeMap))
            {
                return;
            }

            ThingDef cannonDef = DefDatabase<ThingDef>.GetNamed("WotF_AstralWarpCannon");
            Thing cannon = SpawnBuilding(cannonDef, center, homeMap);
            if (cannon == null)
            {
                Messages.Message("Failed to spawn Astral Warp Cannon.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            CompRefuelable refuelable = cannon.TryGetComp<CompRefuelable>();
            if (refuelable != null && refuelable.Props.fuelCapacity > refuelable.Fuel)
            {
                refuelable.Refuel(refuelable.Props.fuelCapacity - refuelable.Fuel);
            }

            // Spawn mana node + 4 batteries + resonator + damper within cannon link radius (12.9).
            Thing node = SpawnBuildingNear(homeMap, center, DefDatabase<ThingDef>.GetNamed("WotF_ManaNode"), 5, 8);
            ThingDef batteryDef = DefDatabase<ThingDef>.GetNamed("WotF_ManaBattery");
            IntVec3 batteryAnchor = node?.Position ?? center;
            for (int i = 0; i < 4; i++)
            {
                SpawnBuildingNear(homeMap, batteryAnchor, batteryDef, 1, 5);
            }

            SpawnBuildingNear(homeMap, center, DefDatabase<ThingDef>.GetNamed("WotF_ManaResonator"), 3, 7);
            SpawnBuildingNear(homeMap, center, DefDatabase<ThingDef>.GetNamed("WotF_ManaDamper"), 3, 7);

            IntVec3 designatorCell = FindOpenCellNear(homeMap, center, 4, requireUnroofed: false);
            if (designatorCell.IsValid)
            {
                ThingDef designatorDef = DefDatabase<ThingDef>.GetNamed("WotF_StarlightDesignator");
                GenSpawn.Spawn(ThingMaker.MakeThing(designatorDef), designatorCell, homeMap);
            }

            MapComponent_ManaNetwork manaComp = MapComponent_ManaNetwork.For(homeMap);
            manaComp?.MarkDirty();
            ManaNetwork network = manaComp?.NetworkNear(cannon.Position, DefaultManaLinkRadius);
            network?.Add(network.Capacity);

            // Spawn 3 local enemies outside minRange (15.9) for local bombardment comparison.
            IntVec3 localTargetCenter = FindOpenCellAtDistance(homeMap, center, 24, 34);
            if (localTargetCenter.IsValid)
            {
                SpawnEnemySquad(homeMap, localTargetCenter, 3, out _);
            }

            // Generate an adjacent world-map site for cross-map cannon testing.
            if (!TileFinder.TryFindNewSiteTile(out PlanetTile remoteTile, homeMap.Tile, minDist: 2, maxDist: 10))
            {
                Messages.Message("Cannon & local targets ready, but no free world tile was found for remote map.", cannon, MessageTypeDefOf.NeutralEvent, false);
                return;
            }

            Faction enemyFaction = Find.FactionManager.RandomEnemyFaction(allowHidden: false, allowDefeated: true, allowNonHumanlike: false)
                ?? Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.HostileTo(Faction.OfPlayer) && !f.Hidden);
            if (enemyFaction == null)
            {
                Messages.Message("Cannon ready, but no hostile faction is available for remote map.", cannon, MessageTypeDefOf.RejectInput, false);
                return;
            }

            Site site = SiteMaker.MakeSite((SitePartDef)null, remoteTile, enemyFaction);
            Find.WorldObjects.Add(site);
            Map remoteMap = GetOrGenerateMapUtility.GetOrGenerateMap(site.Tile, new IntVec3(120, 1, 120), null);
            if (remoteMap == null)
            {
                Messages.Message("Cannon ready, but failed to generate remote demo map.", cannon, MessageTypeDefOf.RejectInput, false);
                return;
            }

            IntVec3 remoteBase = DropCellFinder.RandomDropSpot(remoteMap);
            if (!remoteBase.IsValid)
            {
                remoteBase = remoteMap.Center;
            }

            Pawn scout = SpawnRemoteScout(remoteMap, remoteBase);
            IntVec3 enemyCell = FindOpenCellAtDistance(remoteMap, remoteBase, 18, 28);
            if (!enemyCell.IsValid)
            {
                enemyCell = remoteBase;
            }

            List<Pawn> remoteEnemies = SpawnEnemySquad(remoteMap, enemyCell, 5, out _);
            Thing_AstralBeacon beacon = SpawnTrackedBeacon(remoteMap, enemyCell, remoteEnemies.FirstOrDefault(), 18000);

            var targets = new List<GlobalTargetInfo> { cannon };
            if (beacon != null)
            {
                targets.Add(beacon);
            }
            else if (scout != null)
            {
                targets.Add(scout);
            }

            Find.LetterStack.ReceiveLetter(
                "Cross-map cannon demo ready",
                "An Astral Warp Cannon (5/5 warp cores, full mana network) is ready on your home map, and a remote enemy encampment has been generated on a nearby tile with a Starlight Designator scout and an active Astral Beacon.\n\nTest either way:\n1. Click the cannon on your home map -> 'Cross-map beacon strike' -> pick the remote beacon.\n2. Jump to the remote map, click the active beacon -> 'Call astral warp cannon strike' (or test the scout's Starlight Designator / Hex spell).",
                LetterDefOf.PositiveEvent,
                new LookTargets(targets));

            WotfLog.Info(WotfLog.ModuleArtillery,
                $"Spawned cross-map cannon demo: home={homeMap.Tile}, remote={remoteMap.Tile}, enemies={remoteEnemies.Count}.");
        }

        [DebugAction(Category, "Spawn cannon target beacon", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void SpawnCannonTargetBeacon()
        {
            Map map = Find.CurrentMap;
            IntVec3 center = UI.MouseCell();
            if (map == null || !center.InBounds(map))
            {
                return;
            }

            List<Pawn> enemies = SpawnEnemySquad(map, center, 3, out _);
            Thing_AstralBeacon beacon = SpawnTrackedBeacon(map, center, enemies.FirstOrDefault(), 18000);
            if (beacon != null)
            {
                Messages.Message($"Spawned {enemies.Count} enemies with an active Astral Beacon (5m).", beacon, MessageTypeDefOf.NeutralEvent, false);
            }
        }

        [DebugAction(Category, "Fill mana network", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void FillManaNetwork()
        {
            Map map = Find.CurrentMap;
            IntVec3 cell = UI.MouseCell();
            if (map == null || !cell.InBounds(map))
            {
                return;
            }

            ManaNetwork network = FindNetworkAtOrNear(map, cell);
            if (network == null)
            {
                Messages.Message("No mana network found near cell.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            float added = network.Add(network.Capacity);
            WotfLog.Info("DevTools", $"Filled mana network at {cell}: {network.Stored:0.#}/{network.Capacity:0.#} (+{added:0.#}).");
            Messages.Message($"Mana network filled ({network.Stored:0.#}/{network.Capacity:0.#}).", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction(Category, "Make spell tester", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap)]
        private static void MakeSpellTester(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned)
            {
                return;
            }

            Gene_ForestBloodline bloodline = EnsureMaxBloodline(pawn);
            if (bloodline == null)
            {
                Messages.Message("Failed to grant Forest Bloodline gene.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            EnsureArchmageSpellbook(pawn);
            EnsureSpellStaff(pawn);

            GameComponent_Spellbook bookComp = GameComponent_Spellbook.Current;
            if (bookComp == null)
            {
                Messages.Message("GameComponent_Spellbook is missing.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            int savedCount = 0;
            for (int i = 0; i < DamageSpellPresets.Length; i++)
            {
                (string name, string[] glyphNames) = DamageSpellPresets[i];
                var glyphs = new List<string>(glyphNames.Length);
                for (int g = 0; g < glyphNames.Length; g++)
                {
                    SpellGlyphDef glyphDef = DefDatabase<SpellGlyphDef>.GetNamed(glyphNames[g]);
                    bookComp.Unlock(glyphDef);
                    glyphs.Add(glyphDef.defName);
                }

                var recipe = new SpellRecipe
                {
                    name = name,
                    glyphs = glyphs
                };
                if (bookComp.SaveSlot(pawn, i, recipe, out string reason))
                {
                    savedCount++;
                }
                else
                {
                    WotfLog.Warning("DevTools", $"Failed to save preset spell '{name}' in slot {i}: {reason}");
                }
            }

            bookComp.SetActiveSlot(pawn, 0);
            SpellService.GrantCastAbilityToEligiblePawns();

            bloodline.RefreshMaxFromStats();
            bloodline.OffsetMana(bloodline.MaxMana - bloodline.CurrentMana);

            WotfLog.Info("DevTools", $"Configured {pawn.LabelShort} as spell tester ({savedCount} spells, mana {bloodline.CurrentMana:0.#}/{bloodline.MaxMana:0.#}).");
            Messages.Message($"{pawn.LabelShort} ready with {savedCount} damage spells.", pawn, MessageTypeDefOf.NeutralEvent, false);
        }

        private static List<Pawn> SpawnEnemySquad(Map map, IntVec3 center, int count, out Faction faction)
        {
            var spawned = new List<Pawn>(count);
            faction = Find.FactionManager.RandomEnemyFaction(allowHidden: false, allowDefeated: true, allowNonHumanlike: false)
                ?? Find.FactionManager.AllFactionsListForReading.FirstOrDefault(f => f.HostileTo(Faction.OfPlayer) && !f.Hidden);
            if (faction == null)
            {
                Messages.Message("No hostile faction available.", MessageTypeDefOf.RejectInput, false);
                return spawned;
            }

            PawnKindDef kind = faction.RandomPawnKind() ?? PawnKindDefOf.Pirate;
            for (int i = 0; i < count; i++)
            {
                IntVec3 cell = FindOpenCellNear(map, center, 3, requireUnroofed: true);
                if (!cell.IsValid)
                {
                    cell = FindOpenCellNear(map, center, 5, requireUnroofed: false);
                    if (cell.IsValid && cell.Roofed(map))
                    {
                        RoofDef roof = map.roofGrid.RoofAt(cell);
                        if (roof != null && !roof.isThickRoof)
                        {
                            map.roofGrid.SetRoof(cell, null);
                        }
                    }
                }

                if (!cell.IsValid)
                {
                    continue;
                }

                var request = new PawnGenerationRequest(
                    kind,
                    faction,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true);
                Pawn enemy = PawnGenerator.GeneratePawn(request);
                GenSpawn.Spawn(enemy, cell, map);
                spawned.Add(enemy);
            }

            if (spawned.Count > 0)
            {
                LordMaker.MakeNewLord(
                    faction,
                    new LordJob_DefendPoint(center, wanderRadius: 2f, defendRadius: 3f, isCaravanSendable: false, addFleeToil: false),
                    map,
                    spawned);
            }

            return spawned;
        }

        private static Thing SpawnBuildingNear(Map map, IntVec3 origin, ThingDef def, int minDist, int maxDist)
        {
            IntVec3 cell = FindOpenCellAtDistance(map, origin, minDist, maxDist);
            if (!cell.IsValid)
            {
                cell = FindOpenCellNear(map, origin, maxDist, requireUnroofed: false);
            }

            return cell.IsValid ? SpawnBuilding(def, cell, map) : null;
        }

        private static IntVec3 FindOpenCellAtDistance(Map map, IntVec3 origin, int minDist, int maxDist)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                IntVec3 candidate = FindOpenCellNear(map, origin, maxDist, requireUnroofed: false);
                if (candidate.IsValid && candidate.DistanceTo(origin) >= minDist)
                {
                    return candidate;
                }
            }

            return IntVec3.Invalid;
        }

        private static Pawn SpawnRemoteScout(Map map, IntVec3 nearCell)
        {
            PawnKindDef elfKind = DefDatabase<PawnKindDef>.GetNamed("WotF_Elf_Colonist");
            IntVec3 cell = FindOpenCellNear(map, nearCell, 4, requireUnroofed: false);
            if (!cell.IsValid)
            {
                cell = nearCell;
            }

            var request = new PawnGenerationRequest(
                elfKind,
                Faction.OfPlayer,
                PawnGenerationContext.NonPlayer,
                map.Tile,
                forceGenerateNewPawn: true);
            Pawn scout = PawnGenerator.GeneratePawn(request);
            GenSpawn.Spawn(scout, cell, map);
            Gene_ForestBloodline bloodline = EnsureMaxBloodline(scout);
            EnsureArchmageSpellbook(scout);

            ThingDef designatorDef = DefDatabase<ThingDef>.GetNamed("WotF_StarlightDesignator");
            Apparel designator = (Apparel)ThingMaker.MakeThing(designatorDef);
            scout.apparel?.Wear(designator, dropReplacedApparel: false);

            GameComponent_Spellbook bookComp = GameComponent_Spellbook.Current;
            if (bookComp != null)
            {
                SpellGlyphDef form = DefDatabase<SpellGlyphDef>.GetNamed(SpellDefs.FormProjectile);
                SpellGlyphDef hex = DefDatabase<SpellGlyphDef>.GetNamed("WotF_Effect_Hex");
                bookComp.Unlock(form);
                bookComp.Unlock(hex);
                var recipe = new SpellRecipe
                {
                    name = "Hex Beacon",
                    glyphs = new List<string> { form.defName, hex.defName }
                };
                if (bookComp.SaveSlot(scout, 0, recipe, out _))
                {
                    bookComp.SetActiveSlot(scout, 0);
                }
            }

            SpellService.GrantCastAbilityToEligiblePawns();
            if (bloodline != null)
            {
                bloodline.RefreshMaxFromStats();
                bloodline.OffsetMana(bloodline.MaxMana - bloodline.CurrentMana);
            }

            return scout;
        }

        private static Thing_AstralBeacon SpawnTrackedBeacon(Map map, IntVec3 fallbackCell, Pawn trackedPawn, int lifetimeTicks)
        {
            IntVec3 cell = trackedPawn != null && trackedPawn.Spawned ? trackedPawn.Position : fallbackCell;
            if (!cell.InBounds(map))
            {
                return null;
            }

            ThingDef beaconDef = DefDatabase<ThingDef>.GetNamed(Thing_AstralBeacon.ThingDefName);
            Thing_AstralBeacon beacon = (Thing_AstralBeacon)ThingMaker.MakeThing(beaconDef);
            beacon.Configure(AstralBeaconSource.Designator, trackedPawn, lifetimeTicks, Faction.OfPlayer);
            GenSpawn.Spawn(beacon, cell, map);
            return beacon;
        }

        private static Thing SpawnBuilding(ThingDef def, IntVec3 cell, Map map)
        {
            if (def == null || !cell.InBounds(map))
            {
                return null;
            }

            ThingDef stuff = GenStuff.DefaultStuffFor(def);
            Thing thing = ThingMaker.MakeThing(def, stuff);
            if (def.CanHaveFaction)
            {
                thing.SetFaction(Faction.OfPlayer);
            }

            return GenSpawn.Spawn(thing, cell, map, WipeMode.Vanish);
        }

        private static void PlaceChalkRing(Map map, IntVec3 center, int size, ThingDef chalkDef)
        {
            List<IntVec3> cells = RitualRing.Cells(center, size);
            for (int i = 0; i < cells.Count; i++)
            {
                IntVec3 cell = cells[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                bool alreadyHas = map.thingGrid.ThingsListAt(cell).Any(t => t.def == chalkDef);
                if (!alreadyHas)
                {
                    SpawnBuilding(chalkDef, cell, map);
                }
            }
        }

        private static Thing SpawnManaCluster(Map map, IntVec3 center)
        {
            IntVec3[] nodeOffsets =
            {
                new IntVec3(5, 0, 0),
                new IntVec3(-5, 0, 0),
                new IntVec3(0, 0, 5),
                new IntVec3(0, 0, -5),
                new IntVec3(4, 0, 4),
                new IntVec3(-4, 0, -4)
            };

            IntVec3 nodeCell = IntVec3.Invalid;
            for (int i = 0; i < nodeOffsets.Length; i++)
            {
                IntVec3 candidate = center + nodeOffsets[i];
                if (candidate.InBounds(map) && candidate.Standable(map))
                {
                    nodeCell = candidate;
                    break;
                }
            }

            if (!nodeCell.IsValid)
            {
                nodeCell = FindOpenCellNear(map, center, 8, requireUnroofed: false);
            }

            if (!nodeCell.IsValid)
            {
                return null;
            }

            Thing node = SpawnBuilding(DefDatabase<ThingDef>.GetNamed("WotF_ManaNode"), nodeCell, map);
            ThingDef batteryDef = DefDatabase<ThingDef>.GetNamed("WotF_ManaBattery");

            int batteriesPlaced = 0;
            foreach (IntVec3 adj in GenAdj.CardinalDirections)
            {
                IntVec3 batCell = nodeCell + adj;
                if (!batCell.InBounds(map) || !batCell.Standable(map))
                {
                    continue;
                }

                SpawnBuilding(batteryDef, batCell, map);
                batteriesPlaced++;
                if (batteriesPlaced >= 2)
                {
                    break;
                }
            }

            return node;
        }

        private static int SpawnElfCasters(Map map, IntVec3 center, int count)
        {
            PawnKindDef elfKind = DefDatabase<PawnKindDef>.GetNamed("WotF_Elf_Colonist");
            int spawned = 0;
            for (int i = 0; i < count; i++)
            {
                IntVec3 cell = FindOpenCellNear(map, center, 2, requireUnroofed: false);
                if (!cell.IsValid)
                {
                    cell = FindOpenCellNear(map, center, 5, requireUnroofed: false);
                }

                if (!cell.IsValid)
                {
                    continue;
                }

                var request = new PawnGenerationRequest(
                    elfKind,
                    Faction.OfPlayer,
                    PawnGenerationContext.NonPlayer,
                    map.Tile,
                    forceGenerateNewPawn: true);
                Pawn elf = PawnGenerator.GeneratePawn(request);
                GenSpawn.Spawn(elf, cell, map);
                EnsureMaxBloodline(elf);
                spawned++;
            }

            return spawned;
        }

        private static Gene_ForestBloodline EnsureMaxBloodline(Pawn pawn)
        {
            Gene_ForestBloodline bloodline = Gene_ForestBloodline.Get(pawn);
            if (bloodline == null)
            {
                if (!ModsConfig.BiotechActive || pawn.genes == null)
                {
                    return null;
                }

                GeneDef bloodlineDef = DefDatabase<GeneDef>.GetNamed("WotF_ForestBloodline");
                bloodline = pawn.genes.AddGene(bloodlineDef, false) as Gene_ForestBloodline ?? Gene_ForestBloodline.Get(pawn);
            }

            if (bloodline == null)
            {
                return null;
            }

            while (bloodline.Level < bloodline.MaxLevel)
            {
                bloodline.GainExperience(10000f);
            }

            bloodline.RefreshMaxFromStats();
            bloodline.OffsetMana(bloodline.MaxMana - bloodline.CurrentMana);
            return bloodline;
        }

        private static void EnsureArchmageSpellbook(Pawn pawn)
        {
            if (pawn.apparel == null)
            {
                return;
            }

            ThingDef archmageDef = DefDatabase<ThingDef>.GetNamed("WotF_Spellbook_Archmage");
            Apparel existing = SpellService.WornSpellbook(pawn);
            if (existing != null)
            {
                if (existing.def == archmageDef)
                {
                    return;
                }

                pawn.apparel.Remove(existing);
                existing.Destroy();
            }

            Apparel book = (Apparel)ThingMaker.MakeThing(archmageDef, GenStuff.DefaultStuffFor(archmageDef));
            pawn.apparel.Wear(book, dropReplacedApparel: false);
        }

        private static void EnsureSpellStaff(Pawn pawn)
        {
            if (pawn.equipment == null)
            {
                return;
            }

            if (pawn.equipment.Primary?.GetComp<CompSpellStaff>() != null)
            {
                return;
            }

            if (pawn.equipment.Primary != null)
            {
                pawn.equipment.TryDropEquipment(pawn.equipment.Primary, out _, pawn.Position);
            }

            ThingDef staffDef = DefDatabase<ThingDef>.GetNamed("WotF_SpellStaff");
            ThingWithComps staff = (ThingWithComps)ThingMaker.MakeThing(staffDef, GenStuff.DefaultStuffFor(staffDef));
            pawn.equipment.AddEquipment(staff);
        }

        private static ManaNetwork FindNetworkAtOrNear(Map map, IntVec3 cell)
        {
            List<Thing> things = map.thingGrid.ThingsListAt(cell);
            for (int i = 0; i < things.Count; i++)
            {
                CompManaNode node = things[i].TryGetComp<CompManaNode>();
                if (node?.Network != null)
                {
                    return node.Network;
                }

                CompManaBattery battery = things[i].TryGetComp<CompManaBattery>();
                if (battery?.Network != null)
                {
                    return battery.Network;
                }
            }

            return MapComponent_ManaNetwork.For(map)?.NetworkNear(cell, DefaultManaLinkRadius);
        }

        private static IntVec3 FindOpenCellNear(Map map, IntVec3 center, int radius, bool requireUnroofed)
        {
            if (CellFinder.TryFindRandomCellNear(
                center,
                map,
                radius,
                c => c.InBounds(map) && c.Standable(map) && c.GetFirstPawn(map) == null && (!requireUnroofed || !c.Roofed(map)),
                out IntVec3 result))
            {
                return result;
            }

            return IntVec3.Invalid;
        }
    }
}
