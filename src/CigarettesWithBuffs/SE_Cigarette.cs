using CigarettesWithBuffs.Logic;
using HarmonyLib;

namespace CigarettesWithBuffs
{
    // The buff from a lit cig. The game only has fixed resistance steps, so percentages are applied here.
    internal sealed class SE_Cigarette : SE_Stats
    {
        // True while the game decides whether a player is Cold or Freezing.
        internal static bool CheckingCold;

        // Set on the registered effect. The game's Clone() copies it to each player's copy.
        internal CigaretteDefinition Definition;

        internal void ReadSettings()
        {
            m_staminaRegenMultiplier = 1f + (Definition.StaminaRegenPercent?.Value ?? 0f) / 100f;
            m_eitrRegenMultiplier = 1f + (Definition.EitrRegenPercent?.Value ?? 0f) / 100f;
            m_runStaminaDrainModifier = -(Definition.RunStaminaPercent?.Value ?? 0f) / 100f;
            m_noiseModifier = -(Definition.SneakPercent?.Value ?? 0f) / 100f;
            m_stealthModifier = m_noiseModifier;
            m_addMaxCarryWeight = Definition.CarryWeight?.Value ?? 0f;
            m_raiseSkill = Definition.SkillPercent != null ? Skills.SkillType.All : Skills.SkillType.None;
            m_raiseSkillModifier = (Definition.SkillPercent?.Value ?? 0f) / 100f;
            m_healthRegenMultiplier = 1f + (Definition.HealthRegenPercent?.Value ?? 0f) / 100f;
            m_speedModifier = (Definition.SpeedPercent?.Value ?? 0f) / 100f;
            // The game turns the wind for a ship with this attribute on board. It also reaches players without the mod.
            m_attributes = Definition.TurnsWind ? StatusAttribute.SailingPower : StatusAttribute.None;
            m_fallDamageModifier = -(Definition.FallDamagePercent?.Value ?? 0f) / 100f;
        }

        public override void OnDamaged(HitData hit, Character attacker)
        {
            base.OnDamaged(hit, attacker);
            if (Definition.ResistancePercent == null) return;

            float scale = Resistance.ScaleBeforeGame(Definition.ResistancePercent.Value,
                Factor(m_character.GetDamageModifiers().GetModifier(Definition.Resists)));
            if (Definition.Resists == HitData.DamageType.Poison) hit.m_damage.m_poison *= scale;
            if (Definition.Resists == HitData.DamageType.Frost) hit.m_damage.m_frost *= scale;
            if (Definition.Resists == HitData.DamageType.Fire) hit.m_damage.m_fire *= scale;
        }

        // Any frost resistance keeps players from getting Cold or Freezing, so report some during that check only.
        public override void ModifyDamageMods(ref HitData.DamageModifiers modifiers)
        {
            base.ModifyDamageMods(ref modifiers);
            if (!CheckingCold || Definition.Resists != HitData.DamageType.Frost) return;
            modifiers.Apply(new System.Collections.Generic.List<HitData.DamageModPair>
            {
                new HitData.DamageModPair { m_type = HitData.DamageType.Frost, m_modifier = HitData.DamageModifier.Resistant }
            });
        }

        public override string GetTooltipString()
        {
            string text = base.GetTooltipString();
            if (Definition.SkillPercent != null)
            {
                text += "$cigarettes_skills: <color=orange>+" + Definition.SkillPercent.Value.ToString("0") + "%</color>\n";
            }
            if (Definition.TurnsWind) text += "$cigarettes_wind\n";
            if (Definition.ResistancePercent == null) return text;
            text += "$cigarettes_" + Definition.Resists.ToString().ToLowerInvariant() + "damage: <color=orange>-" +
                    Definition.ResistancePercent.Value.ToString("0") + "%</color>\n";
            if (Definition.Resists == HitData.DamageType.Frost) text += "$cigarettes_warm\n";
            return text;
        }

        // The same numbers as HitData.ApplyModifier.
        private static float Factor(HitData.DamageModifier modifier)
        {
            switch (modifier)
            {
                case HitData.DamageModifier.SlightlyResistant: return 0.75f;
                case HitData.DamageModifier.Resistant: return 0.5f;
                case HitData.DamageModifier.VeryResistant: return 0.25f;
                case HitData.DamageModifier.Immune:
                case HitData.DamageModifier.Ignore: return 0f;
                case HitData.DamageModifier.SlightlyWeak: return 1.25f;
                case HitData.DamageModifier.Weak: return 1.5f;
                case HitData.DamageModifier.VeryWeak: return 2f;
                default: return 1f;
            }
        }
    }

    [HarmonyPatch(typeof(Player), "UpdateEnvStatusEffects")]
    internal static class ColdCheckPatch
    {
        private static void Prefix() => SE_Cigarette.CheckingCold = true;

        // A finalizer also runs if the original throws.
        private static void Finalizer() => SE_Cigarette.CheckingCold = false;
    }
}
