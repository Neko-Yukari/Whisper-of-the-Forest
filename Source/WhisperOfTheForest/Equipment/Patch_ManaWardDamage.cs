using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace WhisperOfTheForest.Equipment
{
    /// <summary>
    /// Mitigates non-absorbed external combat damage via worn <see cref="CompManaWard"/> apparel.
    /// Runs after vanilla's <c>Pawn.PreApplyDamage</c> so shield belts absorb first and
    /// <see cref="DamageInfo"/> updates reach <c>DamageDef.Worker.Apply</c> by ref.
    /// </summary>
    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PreApplyDamage))]
    internal static class Patch_ManaWardDamage
    {
        private static void Postfix(Pawn __instance, ref DamageInfo dinfo, bool absorbed)
        {
            if (absorbed || dinfo.Amount <= 0f || dinfo.IgnoreArmor || dinfo.Def == null
                || !dinfo.Def.harmsHealth || !dinfo.Def.ExternalViolenceFor(__instance)
                || __instance.apparel == null)
            {
                return;
            }

            List<Apparel> worn = __instance.apparel.WornApparel;
            for (int i = 0; i < worn.Count; i++)
            {
                CompManaWard ward = worn[i].GetComp<CompManaWard>();
                if (ward != null && ward.TryMitigate(__instance, ref dinfo))
                {
                    break;
                }
            }
        }
    }
}
