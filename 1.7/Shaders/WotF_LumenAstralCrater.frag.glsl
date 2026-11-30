#version 450

// Procedural Layer-15 HDR Starlight Crater Aftermath shader (premultiplied alpha).
// Renders fractured incandescent starlight fissures, concentric ancient-relic resonance rings,
// a subtle scorched-glass contrast bed, outward 1s pulse waves, and natural 0->1 cooling.
//
// Vertex attribute contract (uses WotF_LumenRibbon.vert.glsl):
//   vColor.r = coolProgress [0..1] (0 = fresh platinum-cyan impact, 1 = cooled twilight indigo)
//   vColor.g = linearBlendSpace flag (1.0 when HDR layer blends in Linear, 0.0 Stored)
//   vColor.b = pulseProgress [0..1] (0 = pulse just fired at center, 1 = pulse finished / inactive)
//   vColor.a = masterAlpha [0..1]
//   vUv.x    = local crater X [-1..+1] (radius = 1 at blast perimeter)
//   vUv.y    = local crater Z [-1..+1]
//   vUv.z    = elapsedSeconds (game-tick synchronized, freezes cleanly on pause)
//   vUv.w    = hdrIntensity multiplier (> 0)

layout(location = 0) in vec4 vColor;
layout(location = 1) in vec4 vUv;

layout(location = 0) out vec4 outColor;

float hash21(vec2 p)
{
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float pnoise(vec2 p, float periodX)
{
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);

    float i0 = mod(i.x, periodX);
    float i1 = mod(i.x + 1.0, periodX);

    float a = hash21(vec2(i0, i.y));
    float b = hash21(vec2(i1, i.y));
    float c = hash21(vec2(i0, i.y + 1.0));
    float d = hash21(vec2(i1, i.y + 1.0));

    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

float fbmP(vec2 p, float basePeriodX)
{
    float sum = 0.0;
    float amp = 0.5;
    float period = basePeriodX;
    for (int i = 0; i < 4; i++)
    {
        sum += amp * pnoise(p, period);
        p = vec2(p.x * 2.0, p.y * 2.05);
        period *= 2.0;
        amp *= 0.5;
    }
    return sum;
}

float ridgedP(vec2 p, float basePeriodX)
{
    float sum = 0.0;
    float amp = 0.54;
    float period = basePeriodX;
    for (int i = 0; i < 3; i++)
    {
        float n = 1.0 - abs(pnoise(p, period) * 2.0 - 1.0);
        sum += amp * n * n * n;
        p = vec2(p.x * 2.0, p.y * 2.11);
        period *= 2.0;
        amp *= 0.5;
    }
    return sum;
}

vec3 decodeStored(vec3 c)
{
    vec3 safeC = max(c, vec3(0.0));
    return mix(pow((safeC + 0.055) / 1.055, vec3(2.4)), safeC / 12.92, lessThanEqual(safeC, vec3(0.04045)));
}

void main()
{
    vec2 p = vUv.xy;
    float r = length(p);
    if (r >= 1.0 || vColor.a <= 0.001)
    {
        outColor = vec4(0.0);
        return;
    }

    float cool = clamp(vColor.r, 0.0, 1.0);
    float pulseU = clamp(vColor.b, 0.0, 1.0);
    float masterAlpha = clamp(vColor.a, 0.0, 1.0);
    float t = vUv.z;
    float hdr = max(0.0, vUv.w);

    // Periodic polar coordinates (uAng in [0..1] wraps cleanly across -pi/+pi; guard r == 0).
    float ang = r > 1e-4 ? atan(p.y, p.x) : 0.0;
    float uAng = fract(ang / 6.28318530718 + 1.0);

    // Subtle slow angular drift + radial domain warp for organic glassy starlight fracture.
    float warp = fbmP(vec2(uAng * 6.0 + t * 0.04, r * 4.5 - t * 0.14), 6.0);
    float fineNoise = fbmP(vec2(uAng * 12.0 - t * 0.06, r * 8.5 + warp * 1.4), 12.0);

    // Primary and secondary radial starlight fissures radiating out from impact epicenter.
    float crackMain = ridgedP(vec2(uAng * 10.0 + (warp - 0.5) * 0.9, r * 3.8 + 0.35), 10.0);
    float crackBranch = ridgedP(vec2(uAng * 18.0 - (warp - 0.5) * 1.3, r * 6.6 - t * 0.08), 18.0);
    float radialFade = 1.0 - smoothstep(0.22, 1.0, r);
    float rimEdgeMask = 1.0 - smoothstep(0.78, 1.0, r);

    // As the crater cools, fissures shrink inward from the perimeter toward the molten heart.
    float crackThreshold = mix(0.46, 0.74, cool) + r * 0.14;
    float fissureGlow = smoothstep(crackThreshold, crackThreshold + 0.24, crackMain * 0.82 + crackBranch * 0.44);
    fissureGlow *= radialFade;

    // Ancient-relic concentric resonance etching inside the scorched basin.
    float ringWave = max(0.0, 0.5 + 0.5 * cos((r * 14.0 - t * 1.6 + warp * 1.2) * 3.14159265));
    float relicRings = pow(ringWave, 5.0) * smoothstep(0.14, 0.36, r) * (1.0 - smoothstep(0.55, 0.95, r)) * (1.0 - 0.72 * cool);

    // Outward 1s pulse surge sweeping across the fissures from r=0 -> r=1.
    float pulseFront = pulseU * 1.08;
    float pulseEnv = sin(pulseU * 3.14159265) * step(pulseU, 0.995);
    float pulseDist = (r - pulseFront) / 0.13;
    float pulseBand = exp(-(pulseDist * pulseDist)) * pulseEnv;
    float pulseBoost = pulseBand * (0.45 + 1.15 * fissureGlow + 0.55 * fineNoise) * rimEdgeMask;

    // Central molten starlight epicenter that cools smoothly over the aftermath duration.
    float corePool = exp(-r * r * mix(4.2, 8.5, cool)) * (1.0 - 0.65 * cool);

    // Dark obsidian/astral scorch base gives glowing fissures crisp contrast on any terrain.
    float scorchDensity = (1.0 - smoothstep(0.34, 0.96, r + (warp - 0.5) * 0.16)) * (0.58 + 0.30 * fineNoise) * (1.0 - 0.42 * cool);
    float scorchAlpha = clamp(scorchDensity * 0.46, 0.0, 0.48);

    float energy = clamp(corePool * 0.95 + fissureGlow * (0.85 - 0.42 * cool) + relicRings * 0.28 + pulseBoost * 0.85, 0.0, 1.5);
    float glowAlpha = clamp(energy * 0.82, 0.0, 0.92);
    float totalAlpha = clamp(max(scorchAlpha, glowAlpha) * masterAlpha, 0.0, 0.94);

    if (totalAlpha <= 0.002)
    {
        outColor = vec4(0.0);
        return;
    }

    // Palette: scorched astral indigo -> twilight blue-violet -> starlight cyan -> ancient gold -> platinum core.
    vec3 scorchIndigo = vec3(0.04, 0.06, 0.13);
    vec3 coolViolet   = vec3(0.32, 0.44, 0.95);
    vec3 starCyan     = vec3(0.34, 0.88, 1.00);
    vec3 ancientGold  = vec3(1.00, 0.82, 0.42);
    vec3 platinumCore = vec3(1.00, 0.99, 0.95);

    float heat = clamp(energy * (1.08 - 0.48 * cool) + pulseBoost * 0.35, 0.0, 1.0);
    vec3 glowCol = mix(coolViolet, starCyan, smoothstep(0.08, 0.45, heat));
    glowCol = mix(glowCol, ancientGold, smoothstep(0.42, 0.74, heat) * (0.65 + 0.35 * fissureGlow));
    glowCol = mix(glowCol, platinumCore, smoothstep(0.72, 0.98, heat));

    vec3 baseCol = mix(scorchIndigo, glowCol, smoothstep(0.04, 0.42, energy));

    if (vColor.g > 0.5)
    {
        baseCol = decodeStored(baseCol);
    }

    // Premultiplied output: scorch bed stays dark & grounded while starlight fissures radiate HDR bloom.
    float radiance = mix(0.18, hdr * mix(1.25, 0.55, cool), smoothstep(0.06, 0.78, energy));
    outColor = vec4(baseCol * (radiance * totalAlpha), totalAlpha);
}
