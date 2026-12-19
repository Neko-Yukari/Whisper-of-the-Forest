using Verse;
using WhisperOfTheForest.Spells;

namespace WhisperOfTheForest.Turrets
{
    public sealed class Window_TurretSpell : Window_Spellbook
    {
        private readonly CompSpellTurret turret;

        public Window_TurretSpell(CompSpellTurret turret)
            : base(turret.TryRequestInscription,
                SpellText.T("WotF_Turret_NewSpell"), SpellText.T("WotF_Turret_RequestWrite"),
                recipe => SpellCost.Derive(recipe.glyphs).mana * turret.Props.manaCostFactor)
        {
            this.turret = turret;
        }

        protected override int StandaloneMaxGlyphs => turret.Props.maxGlyphs;

        protected override string HeaderBadgeText =>
            string.Format("WotF_Turret_HeaderBadge".Translate(), turret.Props.maxGlyphs);

        protected override string SealedSocketTooltip(int socketIndex) =>
            string.Format("WotF_Turret_TooManyGlyphs".Translate(), turret.Props.maxGlyphs);

        protected override bool ValidateCatalogGlyph(SpellGlyphDef glyph, out string reason)
        {
            if (glyph != null)
            {
                if (glyph.kind == SpellGlyphKind.Super)
                {
                    reason = SpellText.T("WotF_Spells.Reason.SuperNoTurret");
                    return false;
                }

                if (glyph.kind == SpellGlyphKind.Form && SpellCompiler.FormOf(glyph) != SpellFormKind.Projectile)
                {
                    reason = SpellText.T("WotF_Turret_ProjectileOnly");
                    return false;
                }

                if (ChainCount >= turret.Props.maxGlyphs)
                {
                    reason = string.Format("WotF_Turret_TooManyGlyphs".Translate(), turret.Props.maxGlyphs);
                    return false;
                }
            }

            return base.ValidateCatalogGlyph(glyph, out reason);
        }

        protected override bool ValidateChain(SpellRecipe recipe, out string reason)
        {
            return CompSpellTurret.CanCompileProjectile(recipe, out reason, turret.Props.maxGlyphs);
        }
    }
}
