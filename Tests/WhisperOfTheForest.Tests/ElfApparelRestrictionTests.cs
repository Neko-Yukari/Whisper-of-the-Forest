using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using AlienRace;
using RimWorld;
using Verse;
using WhisperOfTheForest.Race;

namespace WhisperOfTheForest.Tests
{
    internal static class ElfApparelRestrictionTests
    {
        private static readonly FieldInfo OfficialField =
            typeof(ModContentPack).GetField("official", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("ModContentPack.official field not found");

        private static readonly FieldInfo PackageIdField =
            typeof(ModContentPack).GetField("packageIdInt", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("ModContentPack.packageIdInt field not found");

        internal static IEnumerable<(string Name, Action Run)> All
        {
            get
            {
                yield return ("elf-apparel: allows official and all wotf apparel", AllowsOfficialAndWotf);
                yield return ("elf-apparel: allows milira native and expansion apparel while rejecting milian and foreign whitelist", AllowsMiliraOnlyNotMilianOrForeignWhitelist);
                yield return ("elf-apparel: rejects ratkin and third-party apparel", RejectsRatkinAndThirdParty);
                yield return ("elf-apparel: works cleanly when milira is absent", WorksWithoutMilira);
            }
        }

        private static ModContentPack MakePack(string packageId, bool official = false)
        {
            ModContentPack pack = (ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
            PackageIdField.SetValue(pack, packageId.ToLowerInvariant());
            OfficialField.SetValue(pack, official);
            return pack;
        }

        private static ThingDef Apparel(string defName, ModContentPack pack)
        {
            return new ThingDef
            {
                defName = defName,
                modContentPack = pack,
                apparel = new ApparelProperties()
            };
        }

        private static ThingDef NonApparel(string defName, ModContentPack pack)
        {
            return new ThingDef
            {
                defName = defName,
                modContentPack = pack
            };
        }

        private static ThingDef_AlienRace MakeRace(string defName, ModContentPack pack, bool onlyRestrictedApparel)
        {
            return new ThingDef_AlienRace
            {
                defName = defName,
                modContentPack = pack,
                alienRace = new ThingDef_AlienRace.AlienSettings
                {
                    raceRestriction = new RaceRestrictionSettings
                    {
                        onlyUseRaceRestrictedApparel = onlyRestrictedApparel
                    }
                }
            };
        }

        private static void AllowsOfficialAndWotf()
        {
            ModContentPack core = MakePack("ludeon.rimworld", official: true);
            ModContentPack royalty = MakePack("ludeon.rimworld.royalty", official: true);
            ModContentPack wotf = MakePack("nekoyukari.whisperoftheforest");

            ThingDef_AlienRace elf = MakeRace("Test_WotF_Elf", wotf, onlyRestrictedApparel: true);
            ThingDef coreShirt = Apparel("Test_Apparel_BasicShirt", core);
            ThingDef dlcCrown = Apparel("Test_Apparel_Crown", royalty);
            ThingDef wotfDress = Apparel("Test_WotF_ElvenDress", wotf);
            ThingDef wotfBelt = Apparel("Test_WotF_Spellbook", wotf);
            ThingDef wotfSword = NonApparel("Test_WotF_Sword", wotf);

            elf.alienRace.raceRestriction.apparelList.Add(wotfDress);

            List<ThingDef> restrictedAdded = new List<ThingDef> { wotfDress };
            RaceRestrictionSettings.apparelRestricted.Add(wotfDress);
            elf.alienRace.raceRestriction.whiteApparelList.Add(wotfDress);
            try
            {
                (int official, int wotfCount, int miliraCount, int total) = ElfApparelRestriction.Apply(
                    elf,
                    null,
                    new[] { coreShirt, dlcCrown, wotfDress, wotfBelt, wotfSword });

                Check.Equal(2, official, "official apparel count");
                Check.Equal(1, wotfCount, "newly added non-apparelList wotf apparel count");
                Check.Equal(0, miliraCount, "milira count without milira installed");
                Check.Equal(4, total, "total whitelisted apparel count");

                Check.True(RaceRestrictionSettings.CanWear(coreShirt, elf), "elf can wear core shirt");
                Check.True(RaceRestrictionSettings.CanWear(dlcCrown, elf), "elf can wear DLC crown");
                Check.True(RaceRestrictionSettings.CanWear(wotfDress, elf), "elf can wear wotf dress");
                Check.True(RaceRestrictionSettings.CanWear(wotfBelt, elf), "elf can wear wotf utility/spellbook apparel");
                Check.True(!elf.alienRace.raceRestriction.whiteApparelList.Contains(wotfSword), "non-apparel items must not be added");
            }
            finally
            {
                foreach (ThingDef item in restrictedAdded)
                {
                    RaceRestrictionSettings.apparelRestricted.Remove(item);
                }
            }
        }

        private static void AllowsMiliraOnlyNotMilianOrForeignWhitelist()
        {
            ModContentPack wotf = MakePack("nekoyukari.whisperoftheforest");
            ModContentPack milira = MakePack("ancot.milirarace");
            ModContentPack miliraExt = MakePack("valeries.miliraexpansion");
            ModContentPack thirdParty = MakePack("thirdparty.compat");

            ThingDef_AlienRace elf = MakeRace("Test_WotF_Elf", wotf, onlyRestrictedApparel: true);
            ThingDef_AlienRace miliraRace = MakeRace("Test_Milira_Race", milira, onlyRestrictedApparel: true);

            ThingDef miliraDress = Apparel("Test_Milira_BasicDressI", milira);
            ThingDef miliraExtDress = Apparel("Test_MiliraExt_Dress", miliraExt);
            ThingDef miliraDrone = Apparel("Test_Milira_FloatUnitPack", milira);
            ThingDef milianArmor = Apparel("Test_Milian_LightArmor", milira);
            ThingDef foreignWhitelistApparel = Apparel("Test_ThirdParty_Hat", thirdParty);

            miliraRace.alienRace.raceRestriction.apparelList.Add(miliraDress);
            miliraRace.alienRace.raceRestriction.apparelList.Add(miliraExtDress);
            miliraRace.alienRace.raceRestriction.whiteApparelList.Add(miliraDrone);
            miliraRace.alienRace.raceRestriction.whiteApparelList.Add(foreignWhitelistApparel);

            List<ThingDef> restrictedAdded = new List<ThingDef> { miliraDress, miliraExtDress, milianArmor };
            RaceRestrictionSettings.apparelRestricted.Add(miliraDress);
            RaceRestrictionSettings.apparelRestricted.Add(miliraExtDress);
            RaceRestrictionSettings.apparelRestricted.Add(milianArmor);
            try
            {
                (int _, int _, int miliraCount, int total) = ElfApparelRestriction.Apply(
                    elf,
                    miliraRace,
                    new[] { miliraDress, miliraExtDress, miliraDrone, milianArmor, foreignWhitelistApparel });

                Check.Equal(3, miliraCount, "milira apparelList (including expansion) + native whiteApparelList count");
                Check.Equal(3, total, "total whitelisted apparel count");

                Check.True(RaceRestrictionSettings.CanWear(miliraDress, elf), "elf can wear Milira dress");
                Check.True(RaceRestrictionSettings.CanWear(miliraExtDress, elf), "elf can wear Milira expansion dress registered on Milira apparelList");
                Check.True(RaceRestrictionSettings.CanWear(miliraDrone, elf), "elf can wear Milira native whiteApparelList gear");
                Check.True(!RaceRestrictionSettings.CanWear(milianArmor, elf), "elf must not wear Milian mechanoid armor");
                Check.True(!RaceRestrictionSettings.CanWear(foreignWhitelistApparel, elf), "elf must not inherit third-party patches in Milira whiteApparelList");
            }
            finally
            {
                foreach (ThingDef item in restrictedAdded)
                {
                    RaceRestrictionSettings.apparelRestricted.Remove(item);
                }
            }
        }

        private static void RejectsRatkinAndThirdParty()
        {
            ModContentPack wotf = MakePack("nekoyukari.whisperoftheforest");
            ModContentPack ratkin = MakePack("solaris.ratkinracemod");
            ModContentPack thirdPartyApparel = MakePack("some.fashionmod");

            ThingDef_AlienRace elf = MakeRace("Test_WotF_Elf", wotf, onlyRestrictedApparel: true);
            ThingDef ratkinDress = Apparel("Test_RK_ApronSkirt", ratkin);
            ThingDef unrelatedDress = Apparel("Test_Fashion_Coat", thirdPartyApparel);

            // Ratkin sets onlyUseRaceRestrictedApparel=false and relies on apparelRestricted, OR third-party mods have no restrictions at all.
            RaceRestrictionSettings.apparelRestricted.Add(ratkinDress);
            try
            {
                ElfApparelRestriction.Apply(elf, null, new[] { ratkinDress, unrelatedDress });

                Check.True(!RaceRestrictionSettings.CanWear(ratkinDress, elf), "elf must reject Ratkin apparel");
                Check.True(!RaceRestrictionSettings.CanWear(unrelatedDress, elf), "elf must reject unrestricted third-party apparel");
            }
            finally
            {
                RaceRestrictionSettings.apparelRestricted.Remove(ratkinDress);
            }
        }

        private static void WorksWithoutMilira()
        {
            ModContentPack core = MakePack("ludeon.rimworld", official: true);
            ModContentPack wotf = MakePack("nekoyukari.whisperoftheforest");
            ModContentPack ratkin = MakePack("solaris.ratkinracemod");

            ThingDef_AlienRace elf = MakeRace("Test_WotF_Elf", wotf, onlyRestrictedApparel: true);
            ThingDef vanillaHat = Apparel("Test_Apparel_CowboyHat", core);
            ThingDef elfHat = Apparel("Test_WotF_ElvenSunHat", wotf);
            ThingDef ratkinHat = Apparel("Test_RK_StrawHat", ratkin);

            (int official, int wotfCount, int miliraCount, int total) = ElfApparelRestriction.Apply(
                elf,
                null,
                new[] { vanillaHat, elfHat, ratkinHat });

            Check.Equal(1, official, "official count");
            Check.Equal(1, wotfCount, "wotf count");
            Check.Equal(0, miliraCount, "milira count");
            Check.Equal(2, total, "total count");

            Check.True(RaceRestrictionSettings.CanWear(vanillaHat, elf), "elf can wear vanilla hat without Milira");
            Check.True(RaceRestrictionSettings.CanWear(elfHat, elf), "elf can wear wotf hat without Milira");
            Check.True(!RaceRestrictionSettings.CanWear(ratkinHat, elf), "elf rejects Ratkin hat without Milira");
        }
    }
}
