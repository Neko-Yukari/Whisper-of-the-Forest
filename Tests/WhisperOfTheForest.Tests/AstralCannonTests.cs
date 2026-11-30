using System;
using System.Collections.Generic;
using WhisperOfTheForest.Artillery;

namespace WhisperOfTheForest.Tests
{
    /// <summary>
    /// Seam: AstralCannonRules governs network uniqueness, resonator/damper percentage control,
    /// minimum mana gating, concave diminishing-returns damage, stepped capped blast radius,
    /// and power-scaled charge duration.
    /// </summary>
    internal static class AstralCannonTests
    {
        private static readonly List<AstralCannonTier> SampleTiers = new List<AstralCannonTier>
        {
            new AstralCannonTier
            {
                minMana = 120f, radius = 2.9f, chargeTicks = 150, vfxIntensity = 1.0f,
                aftermathDurationTicks = 240, aftermathPulseIntervalTicks = 60, aftermathDamagePerPulse = 8f
            },
            new AstralCannonTier
            {
                minMana = 300f, radius = 4.5f, chargeTicks = 240, vfxIntensity = 1.35f,
                aftermathDurationTicks = 360, aftermathPulseIntervalTicks = 60, aftermathDamagePerPulse = 12f
            },
            new AstralCannonTier
            {
                minMana = 650f, radius = 6.5f, chargeTicks = 360, vfxIntensity = 1.75f,
                aftermathDurationTicks = 480, aftermathPulseIntervalTicks = 60, aftermathDamagePerPulse = 16f
            },
            new AstralCannonTier
            {
                minMana = 1200f, radius = 8.5f, chargeTicks = 480, vfxIntensity = 2.2f,
                aftermathDurationTicks = 600, aftermathPulseIntervalTicks = 60, aftermathDamagePerPulse = 22f
            }
        };

        internal static IEnumerable<(string, Action)> All => new (string, Action)[]
        {
            ("cannon: one active cannon per network, two or more conflict", OnePerNetworkConflict),
            ("cannon: resonators and dampers shift draw fraction within bounds", DrawFractionBounds),
            ("cannon: shots below minimum mana threshold are refused", BelowMinimumThresholdRefused),
            ("cannon: damage has diminishing returns while radius steps to a hard cap", DiminishingDamageAndSteppedRadius),
            ("cannon: higher power yields longer charge duration and stronger vfx intensity", HigherPowerChargesLonger),
            ("cannon: radial falloff and building damage scaling behave monotonically", RadialAndBuildingScaling),
        };

        private static void OnePerNetworkConflict()
        {
            Check.Equal(false, AstralCannonRules.HasNetworkConflict(0), "0 cannons");
            Check.Equal(false, AstralCannonRules.HasNetworkConflict(1), "1 cannon");
            Check.Equal(true, AstralCannonRules.HasNetworkConflict(2), "2 cannons conflict");
            Check.Equal(true, AstralCannonRules.HasNetworkConflict(4), "4 cannons conflict");
        }

        private static void DrawFractionBounds()
        {
            float baseOnly = AstralCannonRules.ComputeDrawFraction(0.50f, 0.15f, 1.00f, 0.15f, 0, 0.10f, 0);
            Check.True(Math.Abs(baseOnly - 0.50f) < 0.0001f, "base fraction 50%");

            float mixed = AstralCannonRules.ComputeDrawFraction(0.50f, 0.15f, 1.00f, 0.15f, 2, 0.10f, 1);
            Check.True(Math.Abs(mixed - 0.70f) < 0.0001f, "2 resonators (+30%) - 1 damper (-10%) = 70%");

            float upperClamped = AstralCannonRules.ComputeDrawFraction(0.50f, 0.15f, 1.00f, 0.15f, 10, 0.10f, 0);
            Check.True(Math.Abs(upperClamped - 1.00f) < 0.0001f, "clamped at max 100%");

            float lowerClamped = AstralCannonRules.ComputeDrawFraction(0.50f, 0.15f, 1.00f, 0.15f, 0, 0.10f, 10);
            Check.True(Math.Abs(lowerClamped - 0.15f) < 0.0001f, "clamped at min 15%");
        }

        private const float SampleIntraCharge = 0.65f;
        private const float SampleIntraVfx = 0.50f;
        private const float SampleEdgeDamageFactor = 0.35f;

        private static void BelowMinimumThresholdRefused()
        {
            // 200 stored * 50% = 100 < 120 minimum -> refused with shortfall 20.
            AstralShotEvaluation eval = AstralCannonRules.EvaluateShot(
                storedMana: 200f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers);
            Check.Equal(false, eval.CanFire, "below min mana refused");
            Check.True(Math.Abs(eval.ManaShortfall - 20f) < 0.01f, "shortfall is 20 mana");
        }

        private static void DiminishingDamageAndSteppedRadius()
        {
            AstralShotEvaluation low = AstralCannonRules.EvaluateShot(
                storedMana: 400f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 200 mana -> Tier 0
            AstralShotEvaluation mid = AstralCannonRules.EvaluateShot(
                storedMana: 800f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 400 mana -> Tier 1
            AstralShotEvaluation high = AstralCannonRules.EvaluateShot(
                storedMana: 1600f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 800 mana -> Tier 2
            AstralShotEvaluation capA = AstralCannonRules.EvaluateShot(
                storedMana: 2400f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 1200 mana -> Tier 3
            AstralShotEvaluation capB = AstralCannonRules.EvaluateShot(
                storedMana: 10000f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 5000 mana -> still Tier 3 cap

            Check.Equal(true, low.CanFire && mid.CanFire && high.CanFire && capA.CanFire && capB.CanFire, "all fireable");
            Check.Equal(0, low.TierIndex, "200 mana is tier 0");
            Check.Equal(1, mid.TierIndex, "400 mana is tier 1");
            Check.Equal(2, high.TierIndex, "800 mana is tier 2");
            Check.Equal(3, capA.TierIndex, "1200 mana is tier 3");
            Check.Equal(3, capB.TierIndex, "5000 mana stays at tier 3 cap");
            Check.True(Math.Abs(capA.Radius - 8.5f) < 0.001f && Math.Abs(capB.Radius - 8.5f) < 0.001f, "radius capped at 8.5");

            // Damage increases with mana, but damage-per-mana strictly decreases (concave diminishing returns).
            Check.True(mid.Damage > low.Damage && high.Damage > mid.Damage && capB.Damage > capA.Damage, "damage strictly increases");
            float effLow = (low.Damage - 30f) / low.ManaToSpend;
            float effMid = (mid.Damage - 30f) / mid.ManaToSpend;
            float effHigh = (high.Damage - 30f) / high.ManaToSpend;
            Check.True(effLow > effMid && effMid > effHigh, "marginal damage per mana decreases");
        }

        private static void HigherPowerChargesLonger()
        {
            AstralShotEvaluation t1 = AstralCannonRules.EvaluateShot(
                storedMana: 240f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 120 mana
            AstralShotEvaluation t2 = AstralCannonRules.EvaluateShot(
                storedMana: 600f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 300 mana
            AstralShotEvaluation t4 = AstralCannonRules.EvaluateShot(
                storedMana: 2400f, drawFraction: 0.50f, minManaToFire: 120f,
                baseDamage: 30f, damageScale: 4.2f, damageExponent: 0.62f,
                intraTierChargeProgress: SampleIntraCharge, intraTierVfxProgress: SampleIntraVfx,
                tiers: SampleTiers); // 1200 mana

            Check.True(t2.ChargeTicks > t1.ChargeTicks && t4.ChargeTicks > t2.ChargeTicks, "higher power charges longer");
            Check.True(t2.VfxIntensity > t1.VfxIntensity && t4.VfxIntensity > t2.VfxIntensity, "higher power escalates vfx intensity");
            Check.True(t4.PowerNormalized > t2.PowerNormalized && t2.PowerNormalized > t1.PowerNormalized, "normalized power monotonic");
        }

        private static void RadialAndBuildingScaling()
        {
            float center = AstralCannonRules.ComputeRadialDamage(200f, 0f, 5f, SampleEdgeDamageFactor);
            float mid = AstralCannonRules.ComputeRadialDamage(200f, 2.5f, 5f, SampleEdgeDamageFactor);
            float edge = AstralCannonRules.ComputeRadialDamage(200f, 5f, 5f, SampleEdgeDamageFactor);
            float outside = AstralCannonRules.ComputeRadialDamage(200f, 5.1f, 5f, SampleEdgeDamageFactor);

            Check.True(Math.Abs(center - 200f) < 0.01f, "full center damage");
            Check.True(center > mid && mid > edge && edge > 0f, "monotonic radial falloff");
            Check.True(Math.Abs(outside) < 0.001f, "zero outside radius");

            float bld = AstralCannonRules.ApplyBuildingFactor(200f, isBuilding: true, buildingDamageFactor: 0.45f);
            float pawn = AstralCannonRules.ApplyBuildingFactor(200f, isBuilding: false, buildingDamageFactor: 0.45f);
            Check.True(Math.Abs(bld - 90f) < 0.01f && Math.Abs(pawn - 200f) < 0.01f, "building damage factor applies only to buildings");
        }
    }
}
