using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Verse;
using WhisperOfTheForest.Equipment;

namespace WhisperOfTheForest.Tests
{
    /// <summary>
    /// Seam tests for <see cref="CompProperties_ManaWard"/> XML/ConfigErrors validation and
    /// <see cref="CompManaWard.Resolve"/> B1 damage-sharing curve.
    /// </summary>
    internal static class ManaWardTests
    {
        internal static IEnumerable<(string Name, Action Run)> All
        {
            get
            {
                yield return ("mana-ward: mage robe XML declares valid CompProperties_ManaWard exclusively", MageRobeXmlDeclaresValidManaWard);
                yield return ("mana-ward: B1 split absorbs full share above reserve floor", AbsorbsFullShareAboveReserve);
                yield return ("mana-ward: B1 split clamps smoothly at reserve floor and spends nothing below it", ClampsAtReserveFloor);
                yield return ("mana-ward: ConfigErrors rejects out-of-bounds properties", RejectsOutOfBoundsConfig);
            }
        }

        private static string FindRepoPath(string relativePath)
        {
            DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                string candidate = Path.Combine(dir.FullName, relativePath);
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            throw new FileNotFoundException("Could not locate repo file: " + relativePath);
        }

        private static float ParseFloat(XElement parent, string elementName)
        {
            XElement node = parent.Element(elementName)
                ?? throw new InvalidOperationException("Missing element: " + elementName);
            return float.Parse(node.Value.Trim(), CultureInfo.InvariantCulture);
        }

        private static void MageRobeXmlDeclaresValidManaWard()
        {
            XDocument doc = XDocument.Load(FindRepoPath(Path.Combine("1.7", "Defs", "Apparel", "ElvenArmor.xml")));
            XElement robe = doc.Root?
                .Elements("ThingDef")
                .FirstOrDefault(e => string.Equals(e.Element("defName")?.Value.Trim(), "WotF_ElvenMageRobe", StringComparison.Ordinal))
                ?? throw new InvalidOperationException("WotF_ElvenMageRobe ThingDef not found in ElvenArmor.xml");

            string wardClass = typeof(CompProperties_ManaWard).FullName;
            XElement wardComp = robe.Element("comps")?
                .Elements("li")
                .FirstOrDefault(li => string.Equals((string)li.Attribute("Class"), wardClass, StringComparison.Ordinal))
                ?? throw new InvalidOperationException("CompProperties_ManaWard entry not found on WotF_ElvenMageRobe");

            var props = new CompProperties_ManaWard
            {
                absorbFraction = ParseFloat(wardComp, "absorbFraction"),
                manaPerDamage = ParseFloat(wardComp, "manaPerDamage"),
                reserveManaFraction = ParseFloat(wardComp, "reserveManaFraction"),
                defaultEnabled = bool.Parse(wardComp.Element("defaultEnabled")!.Value.Trim()),
                iconPath = wardComp.Element("iconPath")!.Value.Trim(),
            };

            Check.Equal(0.60f, props.absorbFraction, "absorbFraction");
            Check.Equal(1.5f, props.manaPerDamage, "manaPerDamage");
            Check.Equal(0.10f, props.reserveManaFraction, "reserveManaFraction");
            Check.True(props.defaultEnabled, "defaultEnabled should be true");
            Check.Equal(0, props.ConfigErrors(new ThingDef { defName = "WotF_ElvenMageRobe" }).Count(), "XML ConfigErrors");

            foreach (string nonRobeDefName in new[] { "WotF_ElvenLightArmor", "WotF_ElvenWarArmor" })
            {
                XElement armor = doc.Root?
                    .Elements("ThingDef")
                    .FirstOrDefault(e => string.Equals(e.Element("defName")?.Value.Trim(), nonRobeDefName, StringComparison.Ordinal))
                    ?? throw new InvalidOperationException(nonRobeDefName + " ThingDef not found in ElvenArmor.xml");
                bool hasWard = armor.Element("comps")?
                    .Elements("li")
                    .Any(li => string.Equals((string)li.Attribute("Class"), wardClass, StringComparison.Ordinal)) == true;
                Check.True(!hasWard, nonRobeDefName + " must not declare CompProperties_ManaWard");
            }
        }

        private static void AbsorbsFullShareAboveReserve()
        {
            (float remainingDamage, float manaSpent) = CompManaWard.Resolve(
                incomingDamage: 20f,
                currentMana: 130f,
                maxMana: 130f,
                absorbFraction: 0.60f,
                manaPerDamage: 1.5f,
                reserveManaFraction: 0.10f);

            Check.True(Math.Abs(remainingDamage - 8f) < 0.001f, $"remainingDamage expected 8, got {remainingDamage}");
            Check.True(Math.Abs(manaSpent - 18f) < 0.001f, $"manaSpent expected 18, got {manaSpent}");
        }

        private static void ClampsAtReserveFloor()
        {
            (float partialRem, float partialMana) = CompManaWard.Resolve(
                incomingDamage: 20f,
                currentMana: 22f,
                maxMana: 130f,
                absorbFraction: 0.60f,
                manaPerDamage: 1.5f,
                reserveManaFraction: 0.10f);

            Check.True(Math.Abs(partialRem - 14f) < 0.001f, $"partial remainingDamage expected 14, got {partialRem}");
            Check.True(Math.Abs(partialMana - 9f) < 0.001f, $"partial manaSpent expected 9, got {partialMana}");

            (float floorRem, float floorMana) = CompManaWard.Resolve(
                incomingDamage: 20f,
                currentMana: 13f,
                maxMana: 130f,
                absorbFraction: 0.60f,
                manaPerDamage: 1.5f,
                reserveManaFraction: 0.10f);

            Check.True(Math.Abs(floorRem - 20f) < 0.001f, $"floor remainingDamage expected 20, got {floorRem}");
            Check.True(Math.Abs(floorMana) < 0.001f, $"floor manaSpent expected 0, got {floorMana}");
        }

        private static void RejectsOutOfBoundsConfig()
        {
            var dummy = new ThingDef { defName = "Test_Robe" };

            Check.True(
                new CompProperties_ManaWard { absorbFraction = 0f, manaPerDamage = 1.5f, reserveManaFraction = 0.1f, iconPath = "UI/Ritual/ManaCrystal" }
                    .ConfigErrors(dummy).Any(e => e.Contains("absorbFraction")),
                "absorbFraction=0 rejected");
            Check.True(
                new CompProperties_ManaWard { absorbFraction = 1f, manaPerDamage = 1.5f, reserveManaFraction = 0.1f, iconPath = "UI/Ritual/ManaCrystal" }
                    .ConfigErrors(dummy).Any(e => e.Contains("absorbFraction")),
                "absorbFraction=1 rejected");
            Check.True(
                new CompProperties_ManaWard { absorbFraction = 0.6f, manaPerDamage = 0f, reserveManaFraction = 0.1f, iconPath = "UI/Ritual/ManaCrystal" }
                    .ConfigErrors(dummy).Any(e => e.Contains("manaPerDamage")),
                "manaPerDamage=0 rejected");
            Check.True(
                new CompProperties_ManaWard { absorbFraction = 0.6f, manaPerDamage = 1.5f, reserveManaFraction = -0.1f, iconPath = "UI/Ritual/ManaCrystal" }
                    .ConfigErrors(dummy).Any(e => e.Contains("reserveManaFraction")),
                "reserveManaFraction<0 rejected");
            Check.True(
                new CompProperties_ManaWard { absorbFraction = 0.6f, manaPerDamage = 1.5f, reserveManaFraction = 1f, iconPath = "UI/Ritual/ManaCrystal" }
                    .ConfigErrors(dummy).Any(e => e.Contains("reserveManaFraction")),
                "reserveManaFraction=1 rejected");
            Check.True(
                new CompProperties_ManaWard { absorbFraction = 0.6f, manaPerDamage = 1.5f, reserveManaFraction = 0.1f, iconPath = "" }
                    .ConfigErrors(dummy).Any(e => e.Contains("iconPath")),
                "empty iconPath rejected");
        }
    }
}
