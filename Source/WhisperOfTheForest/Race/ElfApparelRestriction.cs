using System;
using System.Collections.Generic;
using AlienRace;
using Verse;

namespace WhisperOfTheForest.Race
{
    /// <summary>
    /// Populates <see cref="RaceRestrictionSettings.whiteApparelList"/> on <c>WotF_Elf</c> once all
    /// Defs have finished loading and <c>ResolveReferences</c> has run.
    ///
    /// <c>WotF_Elf</c> sets <c>onlyUseRaceRestrictedApparel</c> to <c>true</c> in
    /// <c>1.7/Defs/Races/Elf.xml</c> so third-party race apparel (e.g. Ratkin) is rejected by HAR's
    /// <see cref="RaceRestrictionSettings.CanWear"/>. This startup hook grants wear access to:
    /// 1) Official RimWorld Core + DLC apparel (<see cref="ModContentPack.IsOfficialMod"/>);
    /// 2) All apparel from Whisper of the Forest itself (including utility belts and spellbooks not in <c>apparelList</c>);
    /// 3) When <c>Milira_Race</c> is installed, apparel in its <c>apparelList</c> (including Milira expansions
    ///    that patch <c>Milira_Race/apparelList</c>) plus Milira-authored entries in its <c>whiteApparelList</c>.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class ElfApparelRestriction
    {
        private const string ElfRaceDefName = "WotF_Elf";
        private const string MiliraRaceDefName = "Milira_Race";

        static ElfApparelRestriction()
        {
            ThingDef_AlienRace elfRace = DefDatabase<ThingDef>.GetNamedSilentFail(ElfRaceDefName) as ThingDef_AlienRace;
            if (elfRace?.alienRace?.raceRestriction == null)
            {
                WotfLog.Error(WotfLog.ModuleBoot, "ElfApparelRestriction skipped: missing ThingDef_AlienRace '" + ElfRaceDefName + "'.");
                return;
            }

            ThingDef_AlienRace miliraRace = DefDatabase<ThingDef>.GetNamedSilentFail(MiliraRaceDefName) as ThingDef_AlienRace;
            (int official, int wotf, int milira, int total) = Apply(elfRace, miliraRace, DefDatabase<ThingDef>.AllDefsListForReading);
            WotfLog.Info(
                WotfLog.ModuleBoot,
                $"Elf apparel whitelist ready: official={official}, wotf={wotf}, milira={milira}, total={total}, miliraLoaded={(miliraRace != null)}");
        }

        /// <summary>
        /// Appends official, WotF, and optional Milira apparel defs to <paramref name="elfRace"/>'s
        /// <see cref="RaceRestrictionSettings.whiteApparelList"/> without duplicates.
        /// </summary>
        public static (int Official, int Wotf, int Milira, int Total) Apply(
            ThingDef_AlienRace elfRace,
            ThingDef_AlienRace miliraRace,
            IEnumerable<ThingDef> allDefs)
        {
            RaceRestrictionSettings elfRestriction = elfRace.alienRace.raceRestriction;
            HashSet<ThingDef> existing = new HashSet<ThingDef>(elfRestriction.whiteApparelList);

            bool TryAdd(ThingDef def)
            {
                if (def == null || !def.IsApparel || !existing.Add(def))
                {
                    return false;
                }

                elfRestriction.whiteApparelList.Add(def);
                return true;
            }

            int official = 0;
            int wotf = 0;
            ModContentPack elfPack = elfRace.modContentPack;

            foreach (ThingDef def in allDefs)
            {
                if (def == null)
                {
                    continue;
                }

                if (def.modContentPack != null && def.modContentPack.IsOfficialMod)
                {
                    if (TryAdd(def))
                    {
                        official++;
                    }
                }
                else if (elfPack != null && def.modContentPack == elfPack)
                {
                    if (TryAdd(def))
                    {
                        wotf++;
                    }
                }
            }

            int milira = 0;
            RaceRestrictionSettings miliraRestriction = miliraRace?.alienRace?.raceRestriction;
            if (miliraRestriction != null)
            {
                foreach (ThingDef def in miliraRestriction.apparelList)
                {
                    if (TryAdd(def))
                    {
                        milira++;
                    }
                }

                ModContentPack miliraPack = miliraRace.modContentPack;
                if (miliraPack != null)
                {
                    foreach (ThingDef def in miliraRestriction.whiteApparelList)
                    {
                        if (def != null && def.modContentPack == miliraPack && TryAdd(def))
                        {
                            milira++;
                        }
                    }
                }
            }

            return (official, wotf, milira, elfRestriction.whiteApparelList.Count);
        }
    }
}
