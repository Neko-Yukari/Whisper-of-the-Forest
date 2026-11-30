using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperOfTheForest.Artillery
{
    /// <summary>
    /// One stepped power tier on the astral warp cannon. Every numeric threshold and effect knob
    /// lives in XML on <see cref="CompProperties_AstralWarpCannon"/>; code never duplicates defaults.
    /// </summary>
    public sealed class AstralCannonTier
    {
        public float minMana;
        public float radius;
        public int chargeTicks;
        public float vfxIntensity;
        public int aftermathDurationTicks;
        public int aftermathPulseIntervalTicks;
        public float aftermathDamagePerPulse;

        public IEnumerable<string> ConfigErrors(int index)
        {
            string tag = "tiers[" + index + "]: ";
            if (minMana <= 0f) yield return tag + "minMana must be positive";
            if (radius <= 0f) yield return tag + "radius must be positive";
            if (chargeTicks <= 0) yield return tag + "chargeTicks must be positive";
            if (vfxIntensity <= 0f) yield return tag + "vfxIntensity must be positive";
            if (aftermathDurationTicks < 0) yield return tag + "aftermathDurationTicks must not be negative";
            if (aftermathDurationTicks > 0 && aftermathPulseIntervalTicks <= 0)
                yield return tag + "aftermathPulseIntervalTicks must be positive when aftermathDurationTicks > 0";
            if (aftermathDamagePerPulse < 0f) yield return tag + "aftermathDamagePerPulse must not be negative";
        }
    }

    /// <summary>Immutable shot evaluation derived from network state and Def curves.</summary>
    public readonly struct AstralShotEvaluation
    {
        public readonly bool CanFire;
        public readonly float StoredMana;
        public readonly float DrawFraction;
        public readonly float ManaToSpend;
        public readonly float ManaShortfall;
        public readonly float Damage;
        public readonly float Radius;
        public readonly int TierIndex;
        public readonly int TierCount;
        public readonly int ChargeTicks;
        public readonly float VfxIntensity;
        public readonly float PowerNormalized;
        public readonly int AftermathDurationTicks;
        public readonly int AftermathPulseIntervalTicks;
        public readonly float AftermathDamagePerPulse;
        public readonly float NextTierManaNeeded;

        public AstralShotEvaluation(
            bool canFire,
            float storedMana,
            float drawFraction,
            float manaToSpend,
            float manaShortfall,
            float damage,
            float radius,
            int tierIndex,
            int tierCount,
            int chargeTicks,
            float vfxIntensity,
            float powerNormalized,
            int aftermathDurationTicks,
            int aftermathPulseIntervalTicks,
            float aftermathDamagePerPulse,
            float nextTierManaNeeded)
        {
            CanFire = canFire;
            StoredMana = storedMana;
            DrawFraction = drawFraction;
            ManaToSpend = manaToSpend;
            ManaShortfall = manaShortfall;
            Damage = damage;
            Radius = radius;
            TierIndex = tierIndex;
            TierCount = tierCount;
            ChargeTicks = chargeTicks;
            VfxIntensity = vfxIntensity;
            PowerNormalized = powerNormalized;
            AftermathDurationTicks = aftermathDurationTicks;
            AftermathPulseIntervalTicks = aftermathPulseIntervalTicks;
            AftermathDamagePerPulse = aftermathDamagePerPulse;
            NextTierManaNeeded = nextTierManaNeeded;
        }
    }

    /// <summary>
    /// Stateless rules shared by <see cref="CompAstralWarpCannon"/> and offline seam tests:
    /// network uniqueness, resonator/damper percentage control, diminishing-returns damage,
    /// stepped radius with hard cap, and power-scaled charge duration.
    /// </summary>
    public static class AstralCannonRules
    {
        /// <summary>One active cannon per mana network; two or more active cannons trigger resonance lock.</summary>
        public static bool HasNetworkConflict(int activeCannonCount) => activeCannonCount > 1;

        /// <summary>Computes the effective mana-draw percentage clamped to [minFraction, maxFraction].</summary>
        public static float ComputeDrawFraction(
            float baseFraction,
            float minFraction,
            float maxFraction,
            float resonatorDelta,
            int activeResonators,
            float damperDelta,
            int activeDampers)
        {
            float raw = baseFraction
                + Math.Max(0, activeResonators) * resonatorDelta
                - Math.Max(0, activeDampers) * damperDelta;
            return Mathf.Clamp(raw, minFraction, maxFraction);
        }

        /// <summary>
        /// Evaluates a shot from current network stored mana and draw percentage.
        /// Damage follows a concave diminishing-returns curve; radius steps across tiers and stops at
        /// the final tier's cap; charge duration grows with power across and within tiers.
        /// </summary>
        public static AstralShotEvaluation EvaluateShot(
            float storedMana,
            float drawFraction,
            float minManaToFire,
            float baseDamage,
            float damageScale,
            float damageExponent,
            float intraTierChargeProgress,
            float intraTierVfxProgress,
            IReadOnlyList<AstralCannonTier> tiers)
        {
            if (tiers == null || tiers.Count == 0)
            {
                throw new ArgumentException("AstralCannonRules.EvaluateShot requires at least one tier", nameof(tiers));
            }

            float safeStored = Math.Max(0f, storedMana);
            float manaToSpend = safeStored * Mathf.Clamp01(drawFraction);
            if (manaToSpend + 0.0001f < minManaToFire)
            {
                return new AstralShotEvaluation(
                    canFire: false,
                    storedMana: safeStored,
                    drawFraction: drawFraction,
                    manaToSpend: manaToSpend,
                    manaShortfall: Math.Max(0f, minManaToFire - manaToSpend),
                    damage: 0f,
                    radius: tiers[0].radius,
                    tierIndex: 0,
                    tierCount: tiers.Count,
                    chargeTicks: tiers[0].chargeTicks,
                    vfxIntensity: tiers[0].vfxIntensity,
                    powerNormalized: 0f,
                    aftermathDurationTicks: tiers[0].aftermathDurationTicks,
                    aftermathPulseIntervalTicks: tiers[0].aftermathPulseIntervalTicks,
                    aftermathDamagePerPulse: tiers[0].aftermathDamagePerPulse,
                    nextTierManaNeeded: Math.Max(0f, minManaToFire - manaToSpend));
            }

            int tierIndex = 0;
            for (int i = 1; i < tiers.Count; i++)
            {
                if (manaToSpend + 0.0001f >= tiers[i].minMana)
                {
                    tierIndex = i;
                }
                else
                {
                    break;
                }
            }

            AstralCannonTier tier = tiers[tierIndex];
            AstralCannonTier lastTier = tiers[tiers.Count - 1];

            // Concave diminishing returns: every extra mana adds damage, but marginal gain tapers off.
            float damage = baseDamage + damageScale * Mathf.Pow(manaToSpend, damageExponent);

            // Charge time escalates visibly with power: smooth progression toward the next tier, capped at top tier.
            int chargeTicks = tier.chargeTicks;
            float nextTierManaNeeded = 0f;
            if (tierIndex + 1 < tiers.Count)
            {
                AstralCannonTier next = tiers[tierIndex + 1];
                nextTierManaNeeded = Math.Max(0f, next.minMana - manaToSpend);
                float span = next.minMana - tier.minMana;
                if (span > 0.001f)
                {
                    float intra = Mathf.Clamp01((manaToSpend - tier.minMana) / span);
                    chargeTicks = Mathf.RoundToInt(Mathf.Lerp(tier.chargeTicks, next.chargeTicks, intra * intraTierChargeProgress));
                }
            }

            float fullSpan = lastTier.minMana - minManaToFire;
            float powerNormalized = fullSpan > 0.001f
                ? Mathf.Clamp01((manaToSpend - minManaToFire) / fullSpan)
                : (tiers.Count > 1 ? tierIndex / (float)(tiers.Count - 1) : 1f);

            float vfxIntensity = tier.vfxIntensity;
            if (tierIndex + 1 < tiers.Count)
            {
                AstralCannonTier next = tiers[tierIndex + 1];
                float span = next.minMana - tier.minMana;
                if (span > 0.001f)
                {
                    float intra = Mathf.Clamp01((manaToSpend - tier.minMana) / span);
                    vfxIntensity = Mathf.Lerp(tier.vfxIntensity, next.vfxIntensity, intra * intraTierVfxProgress);
                }
            }

            return new AstralShotEvaluation(
                canFire: true,
                storedMana: safeStored,
                drawFraction: drawFraction,
                manaToSpend: manaToSpend,
                manaShortfall: 0f,
                damage: damage,
                radius: tier.radius,
                tierIndex: tierIndex,
                tierCount: tiers.Count,
                chargeTicks: Math.Max(1, chargeTicks),
                vfxIntensity: vfxIntensity,
                powerNormalized: powerNormalized,
                aftermathDurationTicks: tier.aftermathDurationTicks,
                aftermathPulseIntervalTicks: tier.aftermathPulseIntervalTicks,
                aftermathDamagePerPulse: tier.aftermathDamagePerPulse,
                nextTierManaNeeded: nextTierManaNeeded);
        }

        /// <summary>Linear radial falloff from 100% at center down to <paramref name="edgeDamageFactor"/> at the outer edge.</summary>
        public static float ComputeRadialDamage(float centerDamage, float distance, float radius, float edgeDamageFactor)
        {
            if (centerDamage <= 0f || radius <= 0f || distance > radius)
            {
                return 0f;
            }

            float ratio = Mathf.Clamp01(distance / radius);
            return centerDamage * Mathf.Lerp(1f, edgeDamageFactor, ratio);
        }

        /// <summary>Scales structure damage separately so arcane blasts preserve loot and walls as tuned.</summary>
        public static float ApplyBuildingFactor(float rawDamage, bool isBuilding, float buildingDamageFactor)
        {
            return isBuilding ? rawDamage * buildingDamageFactor : rawDamage;
        }
    }
}
