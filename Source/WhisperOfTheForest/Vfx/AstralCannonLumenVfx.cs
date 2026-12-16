using System;
using System.Collections.Generic;
using RimLumen.Core.Api;
using RimLumen.Core.Contracts;
using RimLumen.Core.Rendering;
using UnityEngine;
using Verse;
using Verse.Sound;
using NumVector3 = System.Numerics.Vector3;

namespace WhisperOfTheForest.Vfx
{
    public sealed class AstralCannonChargeVfxDef : VfxDef
    {
        public string lumenChargeEffectId;
        public string lumenLaunchEffectId;
        public SoundDef chargeSound;
        public SoundDef pinchSound;
        public SoundDef launchSound;
        public float baseRadiusCells;
        public float coreMaxRadiusCells;
        public float focalMinHeightCells;
        public float focalMaxHeightCells;
        public float preReleasePinchSeconds;
        public float overloadProgressThreshold;
        public float highTierOverloadProgressThreshold;
        public float launchColumnHeightCells;
        public float launchColumnWidthCells;
        public float launchDurationSeconds;
        public float launchMaxLumenScale;
        public int spiralArmCount;
        public string chargeColorHex;
        public string coreColorHex;
        public string accentColorHex;
        public string overloadColorHex;
        public float hdrMultiplier;
        public float ribbonEdgePower;

        public override bool SupportsState(string state) => state == VfxStates.Release;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (lumenChargeEffectId.NullOrEmpty() || lumenLaunchEffectId.NullOrEmpty())
                yield return "lumenChargeEffectId and lumenLaunchEffectId are required";
            if (baseRadiusCells <= 0f || coreMaxRadiusCells <= 0f
                || focalMinHeightCells <= 0f || focalMaxHeightCells < focalMinHeightCells
                || preReleasePinchSeconds < 0f
                || launchColumnHeightCells <= 0f || launchColumnWidthCells <= 0f
                || launchDurationSeconds <= 0f || launchMaxLumenScale < 1f)
                yield return "charge and launch geometry/duration fields must be positive";
            if (overloadProgressThreshold <= 0f || overloadProgressThreshold > 1f
                || highTierOverloadProgressThreshold <= 0f || highTierOverloadProgressThreshold > 1f)
                yield return "overload progress thresholds must lie in (0, 1]";
            if (spiralArmCount < 2) yield return "spiralArmCount must be at least 2";
            if (!VfxColors.IsValid(chargeColorHex) || !VfxColors.IsValid(coreColorHex)
                || !VfxColors.IsValid(accentColorHex) || !VfxColors.IsValid(overloadColorHex))
                yield return "charge/core/accent/overload color hexes must be " + VfxColors.Format;
            if (hdrMultiplier <= 0f || ribbonEdgePower <= 0f)
                yield return "hdrMultiplier and ribbonEdgePower must be positive";
        }
    }

    public sealed class AstralCannonImpactVfxDef : VfxDef
    {
        public string lumenWarningEffectId;
        public string lumenImpactEffectId;
        public List<string> lumenImpactTierEffectIds = new List<string>();
        public SoundDef warningSound;
        public SoundDef impactSoundLow;
        public SoundDef impactSoundHigh;
        public int highImpactMinTier;
        public SoundDef pulseSound;
        public float warningReferenceRadius;
        public float skyDropHeightCells;
        public float skyDropTiltCells;
        public float dropLeadSeconds;
        public float flashDurationSeconds;
        public float shockwaveDurationSeconds;
        public float pulseWaveDurationSeconds;
        public float defaultAftermathSeconds;
        public float craterFadeInSeconds;
        public float craterFadeOutFraction;
        public float craterHdrMultiplier;
        public float explosionPulseRadiusFactor;
        public string warningColorHex;
        public string coreColorHex;
        public string shockColorHex;
        public string overloadColorHex;
        public string aftermathColorHex;
        public float hdrMultiplier;
        public float ribbonEdgePower;

        public override bool SupportsState(string state) =>
            state == VfxStates.Impact || state == VfxStates.Pulse || state == VfxStates.Sustain;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (lumenWarningEffectId.NullOrEmpty() || lumenImpactEffectId.NullOrEmpty())
                yield return "lumenWarningEffectId and lumenImpactEffectId are required";
            if (lumenImpactTierEffectIds == null || lumenImpactTierEffectIds.Count == 0)
                yield return "lumenImpactTierEffectIds must declare at least one tier effect";
            else
            {
                for (int i = 0; i < lumenImpactTierEffectIds.Count; i++)
                {
                    if (lumenImpactTierEffectIds[i].NullOrEmpty())
                        yield return "lumenImpactTierEffectIds[" + i + "] must not be empty";
                }
            }

            if (highImpactMinTier < 0)
                yield return "highImpactMinTier must be >= 0";
            if (warningReferenceRadius <= 0f || skyDropHeightCells <= 0f || dropLeadSeconds <= 0f
                || flashDurationSeconds <= 0f || shockwaveDurationSeconds <= 0f
                || pulseWaveDurationSeconds <= 0f || defaultAftermathSeconds <= 0f
                || craterFadeInSeconds <= 0f || craterHdrMultiplier <= 0f || explosionPulseRadiusFactor <= 0f)
                yield return "impact geometry, crater and duration fields must be positive";
            if (craterFadeOutFraction <= 0f || craterFadeOutFraction >= 1f)
                yield return "craterFadeOutFraction must lie in (0, 1)";
            if (!VfxColors.IsValid(warningColorHex) || !VfxColors.IsValid(coreColorHex)
                || !VfxColors.IsValid(shockColorHex) || !VfxColors.IsValid(overloadColorHex)
                || !VfxColors.IsValid(aftermathColorHex))
                yield return "warning/core/shock/overload/aftermath colors must be " + VfxColors.Format;
            if (hdrMultiplier <= 0f || ribbonEdgePower <= 0f)
                yield return "hdrMultiplier and ribbonEdgePower must be positive";
        }
    }

    public sealed class AstralBeaconVfxDef : VfxDef
    {
        public string lumenBeaconEffectId;
        public float ringRadiusCells;
        public float pillarHeightCells;
        public float pillarWidthCells;
        public float spinRadPerSec;
        public string primaryColorHex;
        public string coreColorHex;
        public string accentColorHex;
        public float hdrMultiplier;
        public float ribbonEdgePower;

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors()) yield return error;
            if (lumenBeaconEffectId.NullOrEmpty())
                yield return "lumenBeaconEffectId is required";
            if (ringRadiusCells <= 0f || pillarHeightCells <= 0f || pillarWidthCells <= 0f)
                yield return "ringRadiusCells, pillarHeightCells and pillarWidthCells must be positive";
            if (!VfxColors.IsValid(primaryColorHex) || !VfxColors.IsValid(coreColorHex) || !VfxColors.IsValid(accentColorHex))
                yield return "primaryColorHex, coreColorHex and accentColorHex must be " + VfxColors.Format;
            if (hdrMultiplier <= 0f || ribbonEdgePower <= 0f)
                yield return "hdrMultiplier and ribbonEdgePower must be positive";
        }
    }

    /// <summary>
    /// Formal RimLumen HDR charge &amp; spatial-warp skyward launch worker for the Astral Warp Cannon.
    /// Smoothly escalates across any charge duration (2.5s..8.0s), transitions into Overload particles + HeatHaze
    /// in the late/high-tier stages, dissipates softly via <c>CancelFade</c> if interrupted, and triggers a crisp
    /// skyward spatial-warp column on <c>VfxStates.Release</c>.
    /// Strictly <c>Find.TickManager.TicksGame</c>-clocked so pausing freezes everything cleanly.
    /// </summary>
    public sealed class AstralCannonChargeVfxWorker : VfxWorker
    {
        private const string StateChargeOverload = "ChargeOverload";

        private AstralCannonChargeVfxDef def;
        private Map map;
        private Thing cannon;
        private int startTick;
        private int chargeTicks;
        private float powerNorm;
        private float intensity;
        private int tierIndex;

        private bool overloadEntered;
        private bool pinchPlayed;
        private bool launched;
        private int launchTick;

        private Color chargeColor;
        private Color coreColor;
        private Color accentColor;
        private Color overloadColor;

        private LumenRibbonMesh mesh;
        private ILumenEffectHandle chargeHandle;
        private ILumenEffectHandle launchHandle;
        private Sustainer chargeSustainer;

        private int lastDrawTick = int.MinValue;
        private LumenColorBlendSpace lastBlendSpace;
        private Vector3 lastOrigin;
        private bool lastLaunched;
        private bool lastOverloadEntered;

        protected override void OnStart()
        {
            def = Def as AstralCannonChargeVfxDef ?? throw new InvalidOperationException("AstralCannonChargeVfxWorker requires AstralCannonChargeVfxDef");
            map = Request.map;
            cannon = Request.follow;
            chargeTicks = Mathf.Max(1, Request.chargeTicks);
            startTick = Find.TickManager.TicksGame - Mathf.Max(0, Request.initialElapsedTicks);
            powerNorm = Mathf.Clamp01(Request.powerNormalized);
            intensity = Request.vfxIntensity > 0f ? Request.vfxIntensity : 1f;
            tierIndex = Mathf.Max(0, Request.powerTier);

            chargeColor = VfxColors.ParseUnity(def.chargeColorHex);
            coreColor = VfxColors.ParseUnity(def.coreColorHex);
            accentColor = VfxColors.ParseUnity(def.accentColorHex);
            overloadColor = VfxColors.ParseUnity(def.overloadColorHex);
            mesh = new LumenRibbonMesh("WotF_AstralCannon_Charge");
            lastDrawTick = int.MinValue;

            if (RimLumenApi.IsReady)
            {
                Vector3 pos = CurrentOrigin();
                chargeHandle = RimLumenApi.Play(new LumenPlayRequest
                {
                    EffectId = def.lumenChargeEffectId,
                    MapIndex = map != null ? map.uniqueID : -1,
                    OriginWorld = new NumVector3(pos.x, 0.25f, pos.z),
                    Scale = Mathf.Lerp(0.88f, 1.38f, powerNorm),
                    RealTime = false
                });
                PushChargeParams(ChargeProgress());
            }

            if (map == Find.CurrentMap && cannon != null && cannon.Spawned && def.chargeSound != null)
            {
                SoundInfo soundInfo = SoundInfo.InMap(cannon, MaintenanceType.PerFrame);
                soundInfo.SetParameter("ChargeProgress", ChargeProgress());
                chargeSustainer = def.chargeSound.TrySpawnSustainer(soundInfo);
            }
        }

        public override void Update(float deltaSeconds)
        {
            if (Finished)
            {
                return;
            }

            if (!launched)
            {
                float progress = ChargeProgress();
                PushChargeParams(progress);

                if (map == Find.CurrentMap)
                {
                    if (chargeSustainer != null && !chargeSustainer.Ended)
                    {
                        chargeSustainer.externalParams["ChargeProgress"] = progress;
                        chargeSustainer.Maintain();
                    }

                    float remainingSec = Mathf.Max(0f, (startTick + chargeTicks - Find.TickManager.TicksGame) / (float)GenTicks.TicksPerRealSecond);
                    if (!pinchPlayed && def.pinchSound != null && def.preReleasePinchSeconds > 0f && remainingSec <= def.preReleasePinchSeconds)
                    {
                        pinchPlayed = true;
                        def.pinchSound.PlayOneShot(new TargetInfo(CurrentOrigin().ToIntVec3(), map));
                    }
                }
                else
                {
                    EndAudio();
                }

                return;
            }

            if (SecondsSince(launchTick) >= def.launchDurationSeconds)
            {
                Finished = true;
            }
        }

        public override void Trigger(string state)
        {
            if (Finished || launched || state != VfxStates.Release)
            {
                return;
            }

            launched = true;
            launchTick = Find.TickManager.TicksGame;
            lastDrawTick = int.MinValue;
            EndAudio();

            // Cut charge particles cleanly right as the launch burst replaces them (no CancelFade ghost).
            if (chargeHandle != null)
            {
                chargeHandle.Stop(allowFadeOut: false);
                chargeHandle = null;
            }

            Vector3 pos = CurrentOrigin();
            if (map == Find.CurrentMap && def.launchSound != null)
            {
                def.launchSound.PlayOneShot(new TargetInfo(pos.ToIntVec3(), map));
            }

            if (RimLumenApi.IsReady)
            {
                float lumenScale = Mathf.Lerp(1f, def.launchMaxLumenScale, powerNorm);
                launchHandle = RimLumenApi.Play(new LumenPlayRequest
                {
                    EffectId = def.lumenLaunchEffectId,
                    MapIndex = map != null ? map.uniqueID : -1,
                    OriginWorld = new NumVector3(pos.x, 0.32f, pos.z),
                    Scale = lumenScale,
                    RealTime = false
                });
                if (launchHandle != null && launchHandle.IsAlive)
                {
                    launchHandle.SetParam("intensity", intensity);
                }
            }
        }

        public override void DrawWorld()
        {
            if (Finished || map != Find.CurrentMap || mesh == null)
            {
                return;
            }

            int nowTick = Find.TickManager.TicksGame;
            Vector3 origin = CurrentOrigin();
            LumenColorBlendSpace blendSpace = RimLumenRenderHost.CurrentFrameColorBlendSpace;
            if (nowTick == lastDrawTick
                && blendSpace == lastBlendSpace
                && launched == lastLaunched
                && overloadEntered == lastOverloadEntered
                && (origin - lastOrigin).sqrMagnitude < 1e-6f)
            {
                if (mesh.HasGeometry)
                {
                    LumenShaders.DrawLumen(mesh.Mesh, LumenShaders.RibbonOver);
                }

                return;
            }

            lastDrawTick = nowTick;
            lastBlendSpace = blendSpace;
            lastLaunched = launched;
            lastOverloadEntered = overloadEntered;
            lastOrigin = origin;

            float altY = AltitudeLayer.MoteOverhead.AltitudeFor() + 0.2f;
            Vector3 center = new Vector3(origin.x, altY, origin.z);

            mesh.Clear();
            if (!launched)
            {
                DrawCharging(center);
            }
            else
            {
                DrawLaunching(center, SecondsSince(launchTick));
            }

            mesh.Upload();
            if (mesh.HasGeometry)
            {
                LumenShaders.DrawLumen(mesh.Mesh, LumenShaders.RibbonOver);
            }
        }

        private void PushChargeParams(float progress)
        {
            if (chargeHandle == null || !chargeHandle.IsAlive)
            {
                return;
            }

            float threshold = tierIndex >= 2 ? def.highTierOverloadProgressThreshold : def.overloadProgressThreshold;
            if (!overloadEntered && (tierIndex >= 1 || powerNorm >= 0.35f) && progress >= threshold)
            {
                overloadEntered = true;
                chargeHandle.GoTo(StateChargeOverload);
            }

            float ramp = progress * progress;
            float rateMult = Mathf.Lerp(0.55f, 1.85f + 0.85f * powerNorm, progress);
            float scaleMult = Mathf.Lerp(1.08f, 0.68f + 0.24f * powerNorm, ramp);
            float intensityMult = Mathf.Lerp(0.65f, intensity * 1.45f, progress);

            chargeHandle.SetParam("rate", rateMult);
            chargeHandle.SetParam("scale", scaleMult);
            chargeHandle.SetParam("intensity", intensityMult);

            // Smoothly shift light colour from starlight cyan -> gold -> blue-violet platinum overload.
            Color lightCol = progress < 0.62f
                ? Color.Lerp(chargeColor, accentColor, progress / 0.62f * 0.55f)
                : Color.Lerp(Color.Lerp(chargeColor, accentColor, 0.55f), overloadColor, (progress - 0.62f) / 0.38f * (0.35f + 0.65f * powerNorm));
            chargeHandle.SetLightColor(new NumVector3(
                Mathf.Clamp01(lightCol.r),
                Mathf.Clamp01(lightCol.g),
                Mathf.Clamp01(lightCol.b)));
            chargeHandle.SetLightIntensity(Mathf.Lerp(0.38f, 1.55f + 0.95f * powerNorm, progress));
        }

        private void DrawCharging(Vector3 center)
        {
            float progress = ChargeProgress();
            float tSec = SecondsSince(startTick);
            float remainingSec = Mathf.Max(0f, (startTick + chargeTicks - Find.TickManager.TicksGame) / (float)GenTicks.TicksPerRealSecond);

            // Pre-release pinch: in the final ~0.30s the outer rings contract sharply into the barrel focal core.
            float pinchU = def.preReleasePinchSeconds > 0f && remainingSec < def.preReleasePinchSeconds
                ? 1f - remainingSec / def.preReleasePinchSeconds
                : 0f;
            float pinchEase = pinchU * pinchU;

            float hdr = def.hdrMultiplier * Mathf.Lerp(0.80f, intensity * 1.45f, progress) * (1f + 0.45f * pinchEase);
            float outerR = def.baseRadiusCells
                * Mathf.Lerp(1.22f + 0.32f * powerNorm, 0.62f, progress * progress)
                * Mathf.Lerp(1f, 0.48f, pinchEase);
            float spin = tSec * (1.7f + 4.2f * progress + 0.75f * tierIndex);

            Color ringCol = progress < 0.6f
                ? Color.Lerp(chargeColor, accentColor, (progress / 0.6f) * 0.45f)
                : Color.Lerp(Color.Lerp(chargeColor, accentColor, 0.45f), overloadColor, ((progress - 0.6f) / 0.4f) * (0.25f + 0.75f * powerNorm));
            ringCol.a = Mathf.Lerp(0.38f, 0.96f, progress);

            // 1. Outer containment astrolabe ring + soft outer bloom halo.
            float baseW = Mathf.Lerp(0.055f, 0.135f * Mathf.Sqrt(intensity), progress);
            mesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, outerR, LumenRibbonMesh.Ortho60AspectZ,
                44, baseW * 2.4f, new Color(ringCol.r, ringCol.g, ringCol.b, ringCol.a * 0.30f),
                hdr * 0.85f, def.ribbonEdgePower + 0.45f);
            mesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, outerR, LumenRibbonMesh.Ortho60AspectZ,
                44, baseW, ringCol, hdr * 1.15f, def.ribbonEdgePower);

            // 2. Ancient engineering astrolabe calibration ticks rotating slowly around the perimeter.
            int tickCount = 6 + tierIndex * 2;
            mesh.AddRadialTickMarks(center, outerR * 0.92f, outerR * (1.14f + 0.08f * progress),
                LumenRibbonMesh.Ortho60AspectZ, tickCount, spin * 0.35f, baseW * 0.65f,
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.50f + 0.45f * progress),
                hdr * 1.1f, def.ribbonEdgePower);

            // 3. Counter-rotating segmented ancient sigil rings (2 layers at Tier 2–3).
            mesh.AddSegmentedEllipseArcs(center, outerR * 0.78f, LumenRibbonMesh.Ortho60AspectZ,
                4 + tierIndex, 0.56f, -spin * 0.92f, 12, baseW * 0.82f,
                new Color(coreColor.r, coreColor.g, coreColor.b, 0.55f + 0.40f * progress),
                hdr * 1.2f, def.ribbonEdgePower, null);

            if (tierIndex >= 2)
            {
                mesh.AddSegmentedEllipseArcs(center, outerR * 0.54f, LumenRibbonMesh.Ortho60AspectZ,
                    3 + tierIndex, 0.48f, spin * 1.45f, 10, baseW * 0.68f,
                    new Color(overloadColor.r, overloadColor.g, overloadColor.b, 0.42f + 0.52f * progress),
                    hdr * 1.3f, def.ribbonEdgePower, null);
            }

            // 4. 3D helical mana inflow arms spiraling up into the barrel focal core.
            int arms = def.spiralArmCount + tierIndex;
            float focalHeight = Mathf.Lerp(def.focalMinHeightCells,
                Mathf.Lerp(def.focalMinHeightCells + 0.6f, def.focalMaxHeightCells, powerNorm), progress);
            for (int i = 0; i < arms; i++)
            {
                float angle = spin + (i / (float)arms) * Mathf.PI * 2f;
                mesh.AddFunnelSpiralArc(
                    center,
                    outerR * 1.04f,
                    0.10f,
                    0.04f,
                    focalHeight,
                    LumenRibbonMesh.Ortho60AspectZ,
                    angle,
                    Mathf.PI * (0.95f + 0.65f * progress),
                    16,
                    0.038f,
                    0.115f * Mathf.Sqrt(intensity),
                    new Color(chargeColor.r, chargeColor.g, chargeColor.b, 0.16f),
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.92f * progress),
                    hdr * 1.15f,
                    def.ribbonEdgePower,
                    null);
            }

            // High-tier overload counter-spirals in cool blue-violet.
            if (overloadEntered)
            {
                int innerArms = 2 + tierIndex;
                for (int i = 0; i < innerArms; i++)
                {
                    float angle = -spin * 1.6f + (i / (float)innerArms) * Mathf.PI * 2f;
                    mesh.AddFunnelSpiralArc(
                        center,
                        outerR * 0.68f,
                        0.06f,
                        focalHeight * 0.18f,
                        focalHeight,
                        LumenRibbonMesh.Ortho60AspectZ,
                        angle,
                        -Mathf.PI * 0.85f,
                        12,
                        0.028f,
                        0.075f,
                        new Color(overloadColor.r, overloadColor.g, overloadColor.b, 0.25f),
                        new Color(coreColor.r, coreColor.g, coreColor.b, 0.94f),
                        hdr * 1.35f,
                        def.ribbonEdgePower,
                        null);
                }
            }

            // 5. Rising crystal core spindle + pulsing platinum bloom disc + overload star flare.
            Vector3 focal = new Vector3(center.x, center.y + 0.05f, center.z + focalHeight * LumenRibbonMesh.Ortho60HeightZ);
            float pulse = 1f + (0.10f + 0.08f * powerNorm) * Mathf.Sin(tSec * (9f + 18f * progress));
            float coreR = def.coreMaxRadiusCells * Mathf.Lerp(0.24f, 1.0f + 0.42f * powerNorm, progress) * pulse * Mathf.Lerp(1f, 1.32f, pinchEase);

            mesh.AddVerticalSpindle(focal, coreR * 1.55f, coreR * 0.72f, 14,
                new Color(ringCol.r, ringCol.g, ringCol.b, 0.18f),
                new Color(coreColor.r, coreColor.g, coreColor.b, 0.92f),
                hdr * 1.25f, def.ribbonEdgePower, null);
            mesh.AddRadialGlowDisc(focal, coreR * 1.75f, 26,
                new Color(ringCol.r, ringCol.g, ringCol.b, 0.62f * progress),
                new Color(ringCol.r, ringCol.g, ringCol.b, 0f),
                hdr, def.ribbonEdgePower, null);
            mesh.AddRadialGlowDisc(focal, coreR, 26,
                new Color(coreColor.r, coreColor.g, coreColor.b, 0.96f),
                new Color(coreColor.r, coreColor.g, coreColor.b, 0f),
                hdr * 1.45f, def.ribbonEdgePower, null);

            if (overloadEntered || pinchEase > 0.05f)
            {
                float flareScale = Mathf.Max(pinchEase, (progress - 0.4f) / 0.6f) * (0.65f + 0.75f * powerNorm);
                mesh.AddCrossStarFlare(focal, coreR * 3.2f * flareScale, coreR * 2.1f * flareScale,
                    0.12f * Mathf.Sqrt(intensity),
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.92f),
                    new Color(overloadColor.r, overloadColor.g, overloadColor.b, 0f),
                    hdr * 1.55f, def.ribbonEdgePower);
            }
        }

        private void DrawLaunching(Vector3 center, float elapsed)
        {
            float u = Mathf.Clamp01(elapsed / def.launchDurationSeconds);
            float fade = (1f - u) * (1f - u);
            float hdr = def.hdrMultiplier * intensity * 1.85f;
            float colHeight = def.launchColumnHeightCells * Mathf.Lerp(0.32f, 1.05f, Mathf.Clamp01(u * 5.2f));
            float colWidth = def.launchColumnWidthCells * Mathf.Lerp(1.22f, 0.14f, u) * Mathf.Sqrt(intensity);

            // Outer blue-violet/cyan spatial-warp sheath + blazing platinum inner core column.
            Vector3 top = new Vector3(center.x, center.y + 0.05f, center.z + colHeight * LumenRibbonMesh.Ortho60HeightZ);
            Color sheathCol = Color.Lerp(chargeColor, overloadColor, 0.45f * powerNorm);
            mesh.AddTaperedSegment(center, top, colWidth * 2.25f, colWidth * 0.78f,
                new Color(sheathCol.r, sheathCol.g, sheathCol.b, 0.88f * fade),
                new Color(sheathCol.r, sheathCol.g, sheathCol.b, 0f),
                hdr, def.ribbonEdgePower, null);
            mesh.AddTaperedSegment(center, top, colWidth, colWidth * 0.28f,
                new Color(coreColor.r, coreColor.g, coreColor.b, 0.98f * fade),
                new Color(coreColor.r, coreColor.g, coreColor.b, 0f),
                hdr * 1.45f, def.ribbonEdgePower, null);

            // Muzzle shock disc & celestial star-spike flash in the opening 0.35s.
            if (u < 0.42f)
            {
                float fu = u / 0.42f;
                float ffade = (1f - fu) * (1f - fu);
                float muzzleR = def.baseRadiusCells * Mathf.Lerp(0.45f, 1.55f, Mathf.Sqrt(fu)) * Mathf.Sqrt(intensity);
                mesh.AddRadialGlowDisc(center, muzzleR, 28,
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.94f * ffade),
                    new Color(chargeColor.r, chargeColor.g, chargeColor.b, 0f),
                    hdr * 1.45f, def.ribbonEdgePower, null);
                mesh.AddCrossStarFlare(center, muzzleR * 1.65f, muzzleR * 0.95f,
                    0.22f * ffade * Mathf.Sqrt(intensity),
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.95f * ffade),
                    new Color(accentColor.r, accentColor.g, accentColor.b, 0f),
                    hdr * 1.6f, def.ribbonEdgePower);
            }

            // Concentric spatial-rift exit rings climbing the warp column (2 at Tier 0 -> 5 at Tier 3).
            int ringCount = 2 + tierIndex;
            for (int i = 0; i < ringCount; i++)
            {
                float h = (0.14f + i * 0.20f) * def.launchColumnHeightCells * Mathf.Lerp(0.32f, 1.15f, u);
                Vector3 rp = new Vector3(center.x, center.y + 0.06f, center.z + h * LumenRibbonMesh.Ortho60HeightZ);
                float rr = Mathf.Lerp(0.48f, (1.95f + 0.62f * i) * Mathf.Sqrt(intensity), Mathf.Sqrt(u));
                Color rc = i % 2 == 0 ? accentColor : sheathCol;
                mesh.AddTiltedEllipseRing(rp, Vector3.right, Vector3.forward, rr, 0.42f, 36,
                    0.14f * fade * Mathf.Sqrt(intensity), new Color(rc.r, rc.g, rc.b, 0.90f * fade),
                    hdr * 1.1f, def.ribbonEdgePower);
            }
        }

        private float ChargeProgress() =>
            Mathf.Clamp01((Find.TickManager.TicksGame - startTick) / (float)chargeTicks);

        private Vector3 CurrentOrigin() =>
            cannon != null && cannon.Spawned && cannon.Map == map ? cannon.DrawPos : Request.origin;

        protected override void Release()
        {
            EndAudio();
            if (chargeHandle != null)
            {
                // Graceful CancelFade dissipation when charging is interrupted/cancelled.
                chargeHandle.Stop(allowFadeOut: true);
                chargeHandle = null;
            }

            if (launchHandle != null)
            {
                launchHandle.Stop(allowFadeOut: true);
                launchHandle = null;
            }

            mesh?.Dispose();
            mesh = null;
            lastDrawTick = int.MinValue;
        }

        private void EndAudio()
        {
            if (chargeSustainer != null)
            {
                if (!chargeSustainer.Ended) chargeSustainer.End();
                chargeSustainer = null;
            }
        }

        private static float SecondsSince(int tick)
        {
            long d = (long)Find.TickManager.TicksGame - tick;
            return d <= 0 ? 0f : d / (float)GenTicks.TicksPerRealSecond;
        }
    }

    /// <summary>
    /// Formal RimLumen HDR warning astrolabe, steep sky-drop starfall lance, power-tiered detonation
    /// (with native RimLumen <c>screenDim</c> underneath HDR — never GUI over-dimming), procedural fractured
    /// starlight crater shader, and smoothly cooling aftermath worker for <c>Thing_AstralStrike</c>.
    /// Never moves, zooms or shakes the camera (AGENTS.md).
    /// </summary>
    public sealed class AstralCannonImpactVfxWorker : VfxWorker
    {
        private const string StateAftermath = "Aftermath";
        private const string NodeSkyDropFlare = "skydrop_flare";
        private const string NodePulseSparks = "pulse_sparks";
        private const string NodePulseWave = "pulse_wave";

        private AstralCannonImpactVfxDef def;
        private Map map;
        private Thing strike;
        private float radius;
        private int warningTicks;
        private int aftermathTicks;
        private int startTick;
        private float powerNorm;
        private float intensity;
        private int tierIndex;

        private bool skyDropTriggered;
        private bool impacted;
        private int impactTick;
        private int lastPulseTick = int.MinValue;

        private Color warningColor;
        private Color coreColor;
        private Color shockColor;
        private Color overloadColor;
        private Color aftermathColor;

        private LumenRibbonMesh ribbonMesh;
        private LumenRibbonMesh craterMesh;
        private ILumenEffectHandle warningHandle;
        private ILumenEffectHandle impactHandle;

        private int lastDrawTick = int.MinValue;
        private LumenColorBlendSpace lastBlendSpace;
        private Vector3 lastPos;
        private bool lastImpacted;
        private int lastCachedPulseTick = int.MinValue;

        protected override void OnStart()
        {
            def = Def as AstralCannonImpactVfxDef ?? throw new InvalidOperationException("AstralCannonImpactVfxWorker requires AstralCannonImpactVfxDef");
            map = Request.map;
            strike = Request.follow;
            radius = Mathf.Max(1f, Request.width * 0.5f);
            warningTicks = Mathf.Max(1, Request.warningTicks);
            aftermathTicks = Request.aftermathTicks > 0
                ? Request.aftermathTicks
                : Mathf.Max(1, Mathf.RoundToInt(def.defaultAftermathSeconds * GenTicks.TicksPerRealSecond));
            powerNorm = Mathf.Clamp01(Request.powerNormalized);
            intensity = Request.vfxIntensity > 0f ? Request.vfxIntensity : 1f;
            tierIndex = Mathf.Max(0, Request.powerTier);

            warningColor = VfxColors.ParseUnity(def.warningColorHex);
            coreColor = VfxColors.ParseUnity(def.coreColorHex);
            shockColor = VfxColors.ParseUnity(def.shockColorHex);
            overloadColor = VfxColors.ParseUnity(def.overloadColorHex);
            aftermathColor = VfxColors.ParseUnity(def.aftermathColorHex);

            ribbonMesh = new LumenRibbonMesh("WotF_AstralCannon_ImpactRibbons");
            craterMesh = new LumenRibbonMesh("WotF_AstralCannon_Crater");
            lastDrawTick = int.MinValue;

            int now = Find.TickManager.TicksGame;
            if (Request.initialState == VfxStates.Sustain)
            {
                impacted = true;
                int minElapsedAfterFlash = Mathf.CeilToInt(Mathf.Max(def.flashDurationSeconds, def.shockwaveDurationSeconds) * GenTicks.TicksPerRealSecond);
                impactTick = now - Mathf.Max(minElapsedAfterFlash, Request.initialElapsedTicks);
                startTick = impactTick - warningTicks;
                StartImpactLumen(initialStateOverride: StateAftermath);
                return;
            }

            startTick = now - Mathf.Max(0, Request.initialElapsedTicks);
            StartWarningLumen();
            if (map == Find.CurrentMap && def.warningSound != null)
            {
                def.warningSound.PlayOneShot(new TargetInfo(CurrentPos().ToIntVec3(), map));
            }
        }

        public override void Update(float deltaSeconds)
        {
            if (Finished)
            {
                return;
            }

            if (!impacted)
            {
                float progress = WarningProgress();
                float remainingSec = Mathf.Max(0f, (startTick + warningTicks - Find.TickManager.TicksGame) / (float)GenTicks.TicksPerRealSecond);

                if (warningHandle != null && warningHandle.IsAlive)
                {
                    warningHandle.SetParam("intensity", Mathf.Lerp(0.75f, 1.35f * Mathf.Sqrt(intensity), progress));
                    warningHandle.SetLightIntensity(Mathf.Lerp(0.55f, 1.55f, progress));
                    if (!skyDropTriggered && remainingSec <= def.dropLeadSeconds)
                    {
                        skyDropTriggered = true;
                        warningHandle.Trigger(NodeSkyDropFlare);
                    }
                }

                return;
            }

            if (impactHandle != null && impactHandle.IsAlive)
            {
                float cool = AftermathCoolProgress();
                float coolHold = 1f - cool * cool;
                impactHandle.SetParam("rate", Mathf.Lerp(1.0f, 0.16f, cool));
                impactHandle.SetLightIntensity(Mathf.Lerp(1.0f, 0.18f, cool * cool));
                if (coolHold < 0.35f)
                {
                    impactHandle.SetLightColor(new NumVector3(0.32f, 0.48f, 0.92f));
                }
            }
        }

        public override void Trigger(string state)
        {
            if (Finished)
            {
                return;
            }

            if (state == VfxStates.Impact && !impacted)
            {
                impacted = true;
                impactTick = Find.TickManager.TicksGame;
                lastDrawTick = int.MinValue;
                StopWarningLumen(allowFadeOut: false);

                Vector3 pos = CurrentPos();
                SoundDef chosenImpactSound = tierIndex >= def.highImpactMinTier && def.impactSoundHigh != null
                    ? def.impactSoundHigh
                    : def.impactSoundLow;
                if (map == Find.CurrentMap && chosenImpactSound != null)
                {
                    chosenImpactSound.PlayOneShot(new TargetInfo(pos.ToIntVec3(), map));
                }

                StartImpactLumen(initialStateOverride: null);
                if (RimLumenApi.IsReady && map != null)
                {
                    RimLumenApi.EmitExplosion(
                        map,
                        new NumVector3(pos.x, 0.1f, pos.z),
                        radius * def.explosionPulseRadiusFactor,
                        intensity);
                }

                return;
            }

            if (state == VfxStates.Pulse && impacted)
            {
                lastPulseTick = Find.TickManager.TicksGame;
                lastDrawTick = int.MinValue;
                if (impactHandle != null && impactHandle.IsAlive)
                {
                    impactHandle.Trigger(NodePulseSparks);
                    impactHandle.Trigger(NodePulseWave);
                }

                if (map == Find.CurrentMap && def.pulseSound != null)
                {
                    def.pulseSound.PlayOneShot(new TargetInfo(CurrentPos().ToIntVec3(), map));
                }
            }
        }

        public override void DrawWorld()
        {
            if (Finished || map != Find.CurrentMap || ribbonMesh == null || craterMesh == null)
            {
                return;
            }

            int nowTick = Find.TickManager.TicksGame;
            Vector3 pos = CurrentPos();
            LumenColorBlendSpace blendSpace = RimLumenRenderHost.CurrentFrameColorBlendSpace;
            if (nowTick == lastDrawTick
                && blendSpace == lastBlendSpace
                && impacted == lastImpacted
                && lastPulseTick == lastCachedPulseTick
                && (pos - lastPos).sqrMagnitude < 1e-6f)
            {
                if (craterMesh.HasGeometry)
                {
                    LumenShaders.DrawLumen(craterMesh.Mesh, LumenShaders.AstralCrater);
                }

                if (ribbonMesh.HasGeometry)
                {
                    LumenShaders.DrawLumen(ribbonMesh.Mesh, LumenShaders.RibbonOver);
                }

                return;
            }

            lastDrawTick = nowTick;
            lastBlendSpace = blendSpace;
            lastImpacted = impacted;
            lastCachedPulseTick = lastPulseTick;
            lastPos = pos;

            float altY = AltitudeLayer.MoteOverhead.AltitudeFor() + 0.15f;
            Vector3 center = new Vector3(pos.x, altY, pos.z);

            craterMesh.Clear();
            ribbonMesh.Clear();

            if (!impacted)
            {
                DrawWarningAndDescent(center);
            }
            else
            {
                DrawImpactAndAftermath(center);
            }

            craterMesh.Upload();
            if (craterMesh.HasGeometry)
            {
                LumenShaders.DrawLumen(craterMesh.Mesh, LumenShaders.AstralCrater);
            }

            ribbonMesh.Upload();
            if (ribbonMesh.HasGeometry)
            {
                LumenShaders.DrawLumen(ribbonMesh.Mesh, LumenShaders.RibbonOver);
            }
        }

        private void DrawWarningAndDescent(Vector3 center)
        {
            float progress = WarningProgress();
            float tSec = SecondsSince(startTick);
            float hdr = def.hdrMultiplier * Mathf.Lerp(0.82f, 1.40f * Mathf.Sqrt(intensity), progress);
            Color outerCol = Color.Lerp(warningColor, overloadColor, 0.35f * powerNorm * progress);

            // 1. Exact blast boundary perimeter (soft outer halo + crisp perimeter line for 100% tactical clarity).
            float rimW = (0.075f + 0.045f * progress) * Mathf.Lerp(1f, 1.25f, powerNorm);
            ribbonMesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, radius, 1f, 56,
                rimW * 2.4f, new Color(outerCol.r, outerCol.g, outerCol.b, 0.24f + 0.16f * progress),
                hdr * 0.85f, def.ribbonEdgePower + 0.45f);
            ribbonMesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, radius, 1f, 56,
                rimW, new Color(outerCol.r, outerCol.g, outerCol.b, 0.78f + 0.18f * progress),
                hdr * 1.1f, def.ribbonEdgePower);

            // 2. Ancient astrolabe perimeter calibration ticks + counter-rotating segmented rune arcs.
            int tickCount = 4 + tierIndex * 2;
            ribbonMesh.AddRadialTickMarks(center, radius * 0.93f, radius * 1.07f, 1f, tickCount,
                tSec * 0.35f, rimW * 0.85f, new Color(aftermathColor.r, aftermathColor.g, aftermathColor.b, 0.62f + 0.32f * progress),
                hdr * 1.15f, def.ribbonEdgePower);

            ribbonMesh.AddSegmentedEllipseArcs(center, radius * 0.90f, 1f, 4 + tierIndex, 0.46f,
                tSec * (1.15f + 2.05f * progress), 12, rimW * 0.95f,
                new Color(coreColor.r, coreColor.g, coreColor.b, 0.78f),
                hdr * 1.18f, def.ribbonEdgePower, null);

            if (tierIndex >= 2)
            {
                ribbonMesh.AddSegmentedEllipseArcs(center, radius * 0.66f, 1f, 4 + tierIndex, 0.38f,
                    -tSec * (1.5f + 2.4f * progress), 10, rimW * 0.72f,
                    new Color(overloadColor.r, overloadColor.g, overloadColor.b, 0.56f + 0.32f * progress),
                    hdr * 1.22f, def.ribbonEdgePower, null);
            }

            // 3. Accelerating contracting countdown ring reaching the center pinpoint right at impact.
            float contractCurve = Mathf.Lerp(progress, progress * progress, 0.35f);
            float contractR = Mathf.Max(0.16f, radius * (1f - contractCurve));
            ribbonMesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, contractR, 1f, 44,
                rimW * 1.15f, new Color(coreColor.r, coreColor.g, coreColor.b, 0.52f + 0.45f * progress),
                hdr * 1.3f, def.ribbonEdgePower);

            // Center lock-on crosshair flare that brightens in the final stretch.
            float lockAlpha = 0.30f + 0.65f * progress * progress;
            float crossArm = Mathf.Lerp(0.45f, 1.15f, powerNorm) * (1.15f - 0.35f * progress);
            ribbonMesh.AddCrossStarFlare(center, crossArm, crossArm, 0.055f,
                new Color(coreColor.r, coreColor.g, coreColor.b, lockAlpha),
                new Color(warningColor.r, warningColor.g, warningColor.b, 0f),
                hdr * 1.25f, def.ribbonEdgePower);

            // 4. Final steep-angle sky-drop starfall lance + compression collars + pre-impact ground spot.
            float remainingSec = Mathf.Max(0f, (startTick + warningTicks - Find.TickManager.TicksGame) / (float)GenTicks.TicksPerRealSecond);
            if (remainingSec <= def.dropLeadSeconds)
            {
                float dropU = Mathf.Clamp01(1f - remainingSec / def.dropLeadSeconds);
                float headH = def.skyDropHeightCells * (1f - dropU);
                float tailLen = Mathf.Lerp(8.5f, 17.5f, powerNorm);
                float tailH = headH + tailLen;
                float tiltSlope = def.skyDropTiltCells / def.skyDropHeightCells;

                Vector3 head = new Vector3(
                    center.x + headH * tiltSlope,
                    center.y + 0.08f,
                    center.z + headH * LumenRibbonMesh.Ortho60HeightZ);
                Vector3 tail = new Vector3(
                    center.x + tailH * tiltSlope,
                    center.y + 0.08f,
                    center.z + tailH * LumenRibbonMesh.Ortho60HeightZ);

                float w = Mathf.Lerp(0.48f, 1.55f, powerNorm);
                Color sheathCol = Color.Lerp(shockColor, overloadColor, 0.5f * powerNorm);
                ribbonMesh.AddTaperedSegment(head, tail, w * 2.1f, w * 0.22f,
                    new Color(sheathCol.r, sheathCol.g, sheathCol.b, 0.96f),
                    new Color(sheathCol.r, sheathCol.g, sheathCol.b, 0f),
                    hdr * 1.75f, def.ribbonEdgePower, null);
                ribbonMesh.AddTaperedSegment(head, tail, w, w * 0.14f,
                    coreColor, new Color(coreColor.r, coreColor.g, coreColor.b, 0f),
                    hdr * 2.35f, def.ribbonEdgePower, null);

                // Incandescent spearhead glare + 2 trailing sonic compression collars.
                ribbonMesh.AddRadialGlowDisc(head, w * 1.55f, 24,
                    coreColor, new Color(shockColor.r, shockColor.g, shockColor.b, 0f),
                    hdr * 2.2f, def.ribbonEdgePower, null);
                for (int c = 1; c <= 2; c++)
                {
                    float ch = headH + tailLen * (0.18f * c);
                    Vector3 cp = new Vector3(
                        center.x + ch * tiltSlope,
                        center.y + 0.09f,
                        center.z + ch * LumenRibbonMesh.Ortho60HeightZ);
                    ribbonMesh.AddTiltedEllipseRing(cp, Vector3.right, Vector3.forward, w * (1.25f + 0.55f * c), 0.36f, 24,
                        0.09f * (1f - 0.25f * c), new Color(aftermathColor.r, aftermathColor.g, aftermathColor.b, 0.78f),
                        hdr * 1.45f, def.ribbonEdgePower);
                }

                // Ground pre-impact illumination glare swelling sharply right before touchdown.
                float preFlash = dropU * dropU;
                ribbonMesh.AddRadialGlowDisc(center, radius * Mathf.Lerp(0.18f, 0.62f, preFlash), 28,
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.65f * preFlash),
                    new Color(shockColor.r, shockColor.g, shockColor.b, 0f),
                    hdr * 1.6f, def.ribbonEdgePower, null);
            }
        }

        private void DrawImpactAndAftermath(Vector3 center)
        {
            float elapsed = SecondsSince(impactTick);
            float cool = AftermathCoolProgress();
            float hdr = def.hdrMultiplier * intensity;

            // 1. Procedural fractured starlight crater (Layer 15 premultiplied shader at queue 3016).
            float fadeIn = Mathf.Clamp01(elapsed / def.craterFadeInSeconds);
            float fadeOutStart = 1f - def.craterFadeOutFraction;
            float fadeOut = cool <= fadeOutStart ? 1f : Mathf.Clamp01((1f - cool) / def.craterFadeOutFraction);
            float craterAlpha = fadeIn * fadeOut * fadeOut;

            float pulseU = 1f;
            if (lastPulseTick != int.MinValue)
            {
                float pe = SecondsSince(lastPulseTick);
                if (pe >= 0f && pe < def.pulseWaveDurationSeconds)
                {
                    pulseU = pe / def.pulseWaveDurationSeconds;
                }
            }

            Vector3 craterCenter = new Vector3(center.x, center.y - 0.02f, center.z);
            craterMesh.AddAstralCraterQuad(
                craterCenter,
                radius * 1.04f,
                elapsed,
                cool,
                pulseU,
                craterAlpha,
                def.craterHdrMultiplier * Mathf.Sqrt(intensity));

            // 2. Primary platinum overexposed core flash + cross-star flare + sky rebound column.
            if (elapsed < def.flashDurationSeconds)
            {
                float u = elapsed / def.flashDurationSeconds;
                float fade = (1f - u) * (1f - u);
                float flashR = radius * Mathf.Lerp(0.32f, 1.24f, Mathf.Sqrt(u));
                Color haloCol = Color.Lerp(shockColor, overloadColor, 0.55f * powerNorm);

                ribbonMesh.AddRadialGlowDisc(center, flashR * 1.25f, 40,
                    new Color(haloCol.r, haloCol.g, haloCol.b, 0.82f * fade),
                    new Color(haloCol.r, haloCol.g, haloCol.b, 0f),
                    hdr * 1.65f, def.ribbonEdgePower, null);
                ribbonMesh.AddRadialGlowDisc(center, flashR * 0.78f, 36,
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.99f * fade),
                    new Color(shockColor.r, shockColor.g, shockColor.b, 0f),
                    hdr * 2.25f, def.ribbonEdgePower, null);

                if (tierIndex >= 1)
                {
                    ribbonMesh.AddCrossStarFlare(center, radius * (1.25f + 0.35f * powerNorm) * Mathf.Sqrt(1f - 0.5f * u),
                        radius * (0.75f + 0.25f * powerNorm), 0.32f * fade * Mathf.Sqrt(intensity),
                        new Color(coreColor.r, coreColor.g, coreColor.b, 0.95f * fade),
                        new Color(haloCol.r, haloCol.g, haloCol.b, 0f),
                        hdr * 2.1f, def.ribbonEdgePower);
                }

                float tiltSlope = def.skyDropTiltCells / def.skyDropHeightCells;
                float colH = def.skyDropHeightCells * Mathf.Lerp(0.42f, 0.85f, powerNorm);
                Vector3 skyTop = new Vector3(
                    center.x + colH * tiltSlope * 0.5f,
                    center.y + 0.1f,
                    center.z + colH * LumenRibbonMesh.Ortho60HeightZ);
                float beamW = Mathf.Lerp(0.75f, 2.65f, powerNorm) * fade;
                ribbonMesh.AddTaperedSegment(center, skyTop, beamW * 1.75f, beamW * 0.28f,
                    new Color(haloCol.r, haloCol.g, haloCol.b, 0.86f * fade),
                    new Color(haloCol.r, haloCol.g, haloCol.b, 0f),
                    hdr * 1.55f, def.ribbonEdgePower, null);
                ribbonMesh.AddTaperedSegment(center, skyTop, beamW, beamW * 0.18f,
                    new Color(coreColor.r, coreColor.g, coreColor.b, 0.98f * fade),
                    new Color(shockColor.r, shockColor.g, shockColor.b, 0f),
                    hdr * 2.05f, def.ribbonEdgePower, null);
            }

            // 3. Stepped multi-ring shockwaves (1 at Tier 0 -> 4 at Tier 3 + Tier 3 elevated dome arc crown).
            if (elapsed < def.shockwaveDurationSeconds)
            {
                float u = elapsed / def.shockwaveDurationSeconds;
                int rings = 1 + tierIndex;
                for (int i = 0; i < rings; i++)
                {
                    float delay = i * 0.085f;
                    float localU = Mathf.Clamp01((u - delay) / Math.Max(0.24f, 1f - delay));
                    if (localU <= 0f || localU >= 1f) continue;

                    float fade = (1f - localU) * (1f - localU);
                    float r = radius * Mathf.Lerp(0.16f, 1.18f + 0.10f * i, Mathf.Sqrt(localU));
                    Color col = i == 0
                        ? coreColor
                        : i == 1
                            ? shockColor
                            : i == 2
                                ? overloadColor
                                : aftermathColor;
                    col.a = 0.94f * fade;
                    ribbonMesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, r, 1f, 56,
                        Mathf.Lerp(0.52f, 0.12f, localU) * Mathf.Sqrt(intensity), col, hdr * 1.55f, def.ribbonEdgePower);
                }

                // Tier 3 elevated starlight shock crown rising above the crater rim.
                if (tierIndex >= 3)
                {
                    float crownFade = (1f - u) * (1f - u);
                    float crownH = Mathf.Lerp(0.8f, 4.6f, Mathf.Sqrt(u));
                    Vector3 crownCenter = new Vector3(center.x, center.y + 0.09f, center.z + crownH * LumenRibbonMesh.Ortho60HeightZ);
                    ribbonMesh.AddTiltedEllipseRing(crownCenter, Vector3.right, Vector3.forward,
                        radius * Mathf.Lerp(0.32f, 0.95f, Mathf.Sqrt(u)), 0.48f, 44,
                        0.26f * crownFade * Mathf.Sqrt(intensity),
                        new Color(overloadColor.r, overloadColor.g, overloadColor.b, 0.82f * crownFade),
                        hdr * 1.45f, def.ribbonEdgePower);
                }
            }

            // 4. Cooling perimeter starlight arcs & 1s pulse waves synced with crater coolProgress.
            float rimAlpha = 0.62f * fadeOut * Mathf.Lerp(1f, 0.25f, cool);
            if (rimAlpha > 0.01f)
            {
                Color cooledRimCol = Color.Lerp(aftermathColor, overloadColor, cool * 0.72f);
                ribbonMesh.AddSegmentedEllipseArcs(center, radius * 0.96f, 1f, 4 + tierIndex, 0.50f,
                    elapsed * 0.55f, 12, 0.072f * Mathf.Lerp(1f, 0.55f, cool),
                    new Color(cooledRimCol.r, cooledRimCol.g, cooledRimCol.b, rimAlpha),
                    hdr * Mathf.Lerp(0.90f, 0.45f, cool), def.ribbonEdgePower, null);
            }

            if (pulseU < 0.995f)
            {
                float pfade = (1f - pulseU) * fadeOut;
                Color pCol = Color.Lerp(shockColor, overloadColor, cool * 0.6f);
                ribbonMesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward,
                    radius * Mathf.Lerp(0.18f, 1.02f, pulseU), 1f, 48, 0.15f * pfade * Mathf.Sqrt(intensity),
                    new Color(pCol.r, pCol.g, pCol.b, 0.80f * pfade),
                    hdr * Mathf.Lerp(1.1f, 0.65f, cool), def.ribbonEdgePower);
            }
        }

        private void StartWarningLumen()
        {
            if (!RimLumenApi.IsReady)
            {
                return;
            }

            Vector3 pos = CurrentPos();
            warningHandle = RimLumenApi.Play(new LumenPlayRequest
            {
                EffectId = def.lumenWarningEffectId,
                MapIndex = map != null ? map.uniqueID : -1,
                OriginWorld = new NumVector3(pos.x, 0.08f, pos.z),
                Scale = radius / def.warningReferenceRadius,
                Follow = FollowStrike,
                RealTime = false
            });
        }

        private void StartImpactLumen(string initialStateOverride)
        {
            if (!RimLumenApi.IsReady)
            {
                return;
            }

            Vector3 pos = CurrentPos();
            string effectId = ResolveImpactEffectId();
            impactHandle = RimLumenApi.Play(new LumenPlayRequest
            {
                EffectId = effectId,
                MapIndex = map != null ? map.uniqueID : -1,
                OriginWorld = new NumVector3(pos.x, 0.16f, pos.z),
                Scale = 1f,
                InitialState = initialStateOverride,
                RealTime = false
            });
        }

        private string ResolveImpactEffectId()
        {
            if (def.lumenImpactTierEffectIds != null && def.lumenImpactTierEffectIds.Count > 0)
            {
                int clamped = Mathf.Clamp(tierIndex, 0, def.lumenImpactTierEffectIds.Count - 1);
                return def.lumenImpactTierEffectIds[clamped];
            }

            return def.lumenImpactEffectId;
        }

        private bool FollowStrike(out NumVector3 pos, out float rot)
        {
            Vector3 p = CurrentPos();
            pos = new NumVector3(p.x, 0.08f, p.z);
            rot = 0f;
            return !Finished && !impacted && strike != null && strike.Spawned && strike.Map == map;
        }

        private float WarningProgress() =>
            Mathf.Clamp01((Find.TickManager.TicksGame - startTick) / (float)warningTicks);

        private float AftermathCoolProgress()
        {
            if (!impacted || aftermathTicks <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01((Find.TickManager.TicksGame - impactTick) / (float)aftermathTicks);
        }

        private Vector3 CurrentPos() =>
            strike != null && strike.Spawned && strike.Map == map ? strike.DrawPos : Request.origin;

        private void StopWarningLumen(bool allowFadeOut)
        {
            if (warningHandle != null)
            {
                warningHandle.Stop(allowFadeOut);
                warningHandle = null;
            }
        }

        protected override void Release()
        {
            StopWarningLumen(allowFadeOut: true);

            if (impactHandle != null)
            {
                impactHandle.Stop(allowFadeOut: true);
                impactHandle = null;
            }

            ribbonMesh?.Dispose();
            ribbonMesh = null;
            craterMesh?.Dispose();
            craterMesh = null;
            lastDrawTick = int.MinValue;
        }

        private static float SecondsSince(int tick)
        {
            long d = (long)Find.TickManager.TicksGame - tick;
            return d <= 0 ? 0f : d / (float)GenTicks.TicksPerRealSecond;
        }
    }

    /// <summary>
    /// High-readability, non-overexposed vertical starlight guide pillar + spinning ancient compass reticle
    /// for <c>Thing_AstralBeacon</c> (follows moving pawns or fixed cells cleanly).
    /// </summary>
    public sealed class AstralBeaconVfxWorker : VfxWorker
    {
        private AstralBeaconVfxDef def;
        private Map map;
        private Thing beacon;
        private int startTick;
        private Color primaryColor;
        private Color coreColor;
        private Color accentColor;
        private LumenRibbonMesh mesh;
        private ILumenEffectHandle beaconHandle;

        private int lastDrawTick = int.MinValue;
        private LumenColorBlendSpace lastBlendSpace;
        private Vector3 lastPos;

        protected override void OnStart()
        {
            def = Def as AstralBeaconVfxDef ?? throw new InvalidOperationException("AstralBeaconVfxWorker requires AstralBeaconVfxDef");
            map = Request.map;
            beacon = Request.follow;
            startTick = Find.TickManager.TicksGame;
            primaryColor = VfxColors.ParseUnity(def.primaryColorHex);
            coreColor = VfxColors.ParseUnity(def.coreColorHex);
            accentColor = VfxColors.ParseUnity(def.accentColorHex);
            mesh = new LumenRibbonMesh("WotF_AstralBeacon");
            lastDrawTick = int.MinValue;

            if (RimLumenApi.IsReady)
            {
                Vector3 pos = CurrentPos();
                beaconHandle = RimLumenApi.Play(new LumenPlayRequest
                {
                    EffectId = def.lumenBeaconEffectId,
                    MapIndex = map != null ? map.uniqueID : -1,
                    OriginWorld = new NumVector3(pos.x, 0.10f, pos.z),
                    Follow = FollowBeacon,
                    RealTime = false
                });
            }
        }

        private bool FollowBeacon(out NumVector3 pos, out float rot)
        {
            Vector3 p = CurrentPos();
            pos = new NumVector3(p.x, 0.10f, p.z);
            rot = 0f;
            return !Finished && beacon != null && beacon.Spawned && beacon.Map == map;
        }

        public override void Update(float deltaSeconds)
        {
            // Lifetime follows Thing_AstralBeacon.
        }

        public override void DrawWorld()
        {
            if (Finished || map != Find.CurrentMap || mesh == null)
            {
                return;
            }

            int nowTick = Find.TickManager.TicksGame;
            Vector3 pos = CurrentPos();
            LumenColorBlendSpace blendSpace = RimLumenRenderHost.CurrentFrameColorBlendSpace;
            if (nowTick == lastDrawTick
                && blendSpace == lastBlendSpace
                && (pos - lastPos).sqrMagnitude < 1e-6f)
            {
                if (mesh.HasGeometry)
                {
                    LumenShaders.DrawLumen(mesh.Mesh, LumenShaders.RibbonOver);
                }

                return;
            }

            lastDrawTick = nowTick;
            lastBlendSpace = blendSpace;
            lastPos = pos;

            float altY = AltitudeLayer.MoteOverhead.AltitudeFor() + 0.1f;
            Vector3 center = new Vector3(pos.x, altY, pos.z);
            float tSec = ((long)nowTick - startTick) / (float)GenTicks.TicksPerRealSecond;
            float pulse = 0.88f + 0.12f * Mathf.Sin(tSec * 3.8f);

            mesh.Clear();

            // 1. Crisp ancient compass ground reticle (counter-rotating outer/inner arcs + 4 gold cardinal ticks).
            mesh.AddSegmentedEllipseArcs(center, def.ringRadiusCells, 1f, 4, 0.52f,
                tSec * def.spinRadPerSec, 10, 0.058f,
                new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.80f * pulse),
                def.hdrMultiplier, def.ribbonEdgePower, null);
            mesh.AddRadialTickMarks(center, def.ringRadiusCells * 0.78f, def.ringRadiusCells * 1.18f, 1f, 4,
                -tSec * def.spinRadPerSec * 0.45f, 0.052f,
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.78f * pulse),
                def.hdrMultiplier * 1.08f, def.ribbonEdgePower);
            mesh.AddTiltedEllipseRing(center, Vector3.right, Vector3.forward, def.ringRadiusCells * 0.50f, 1f, 28,
                0.036f, new Color(coreColor.r, coreColor.g, coreColor.b, 0.65f * pulse),
                def.hdrMultiplier * 1.12f, def.ribbonEdgePower);

            // 2. Slender, translucent vertical starlight guide pillar + slow ascending resonance collar.
            Vector3 top = new Vector3(center.x, center.y + 0.05f, center.z + def.pillarHeightCells * LumenRibbonMesh.Ortho60HeightZ);
            mesh.AddTaperedSegment(center, top, def.pillarWidthCells * 1.65f, def.pillarWidthCells * 0.30f,
                new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0.42f * pulse),
                new Color(primaryColor.r, primaryColor.g, primaryColor.b, 0f),
                def.hdrMultiplier, def.ribbonEdgePower, null);
            mesh.AddTaperedSegment(center, top, def.pillarWidthCells * 0.62f, def.pillarWidthCells * 0.10f,
                new Color(coreColor.r, coreColor.g, coreColor.b, 0.72f * pulse),
                new Color(coreColor.r, coreColor.g, coreColor.b, 0f),
                def.hdrMultiplier * 1.18f, def.ribbonEdgePower, null);

            float riseU = (tSec * 0.55f) % 1f;
            float riseH = def.pillarHeightCells * 0.72f * riseU;
            float riseFade = Mathf.Sin(riseU * Mathf.PI);
            Vector3 collarPos = new Vector3(center.x, center.y + 0.06f, center.z + riseH * LumenRibbonMesh.Ortho60HeightZ);
            mesh.AddTiltedEllipseRing(collarPos, Vector3.right, Vector3.forward,
                def.ringRadiusCells * Mathf.Lerp(0.46f, 0.22f, riseU), 0.42f, 20, 0.042f,
                new Color(accentColor.r, accentColor.g, accentColor.b, 0.64f * riseFade),
                def.hdrMultiplier * 1.15f, def.ribbonEdgePower);

            mesh.Upload();
            if (mesh.HasGeometry)
            {
                LumenShaders.DrawLumen(mesh.Mesh, LumenShaders.RibbonOver);
            }
        }

        private Vector3 CurrentPos() =>
            beacon != null && beacon.Spawned && beacon.Map == map ? beacon.DrawPos : Request.origin;

        protected override void Release()
        {
            if (beaconHandle != null)
            {
                beaconHandle.Stop(allowFadeOut: true);
                beaconHandle = null;
            }

            mesh?.Dispose();
            mesh = null;
            lastDrawTick = int.MinValue;
        }
    }
}
