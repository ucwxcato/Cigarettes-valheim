using BepInEx.Configuration;
using UnityEngine;

namespace CigarettesWithBuffs
{
    // Everything that makes one cig different from another.
    internal sealed class CigaretteDefinition
    {
        internal string PrefabName;
        internal string DisplayName;
        internal string Description;
        internal string DefaultRecipe;
        internal string Station;
        internal int StationLevel = 1;
        internal string HealthWarning;
        internal float DefaultBurnSeconds;
        internal float DefaultStaminaRegenPercent;
        internal float DefaultEitrRegenPercent;
        internal HitData.DamageType Resists;
        internal float DefaultResistancePercent;

        // Looks. Model is the name of the embedded files, made by scripts/convert-model.py.
        internal string Model;
        internal string Icon;
        internal float WornLength = 0.115f;
        internal Color SmokeColor;
        internal float SmokeDensity = 1f;
        internal Color EmberColor = new Color(1f, 0.45f, 0.15f);
        // The base texture's ember is dark orange. The variants' embers already have their final color.
        internal Color EmissionStrength = new Color(2.4f, 2.4f, 2.4f);
        // Alpha 0 means none.
        internal Color BodyGlow;
        internal Color Sparkles;

        internal ConfigEntry<string> Recipe;
        internal ConfigEntry<float> BurnSeconds;
        // Null for cigs that don't have the bonus.
        internal ConfigEntry<float> StaminaRegenPercent;
        internal ConfigEntry<float> EitrRegenPercent;
        internal ConfigEntry<float> ResistancePercent;

        internal string NameToken => "$item_" + PrefabName.ToLowerInvariant();
        internal string DescriptionToken => NameToken + "_desc";
        internal string EffectName => "SE_" + PrefabName;

        internal static readonly CigaretteDefinition MeadowsLights = new CigaretteDefinition
        {
            PrefabName = "CigMeadowsLights",
            DisplayName = "Meadows Lights",
            Description = "Hand-rolled dandelion. Smooth, mild and almost certainly not good for you.",
            DefaultRecipe = "Dandelion:2,Resin:1",
            Station = "piece_workbench",
            DefaultBurnSeconds = 300f,
            DefaultStaminaRegenPercent = 25f,
            HealthWarning = "Odin's Surgeon General warns: may cause Valhalla.",
            Model = "cig",
            Icon = "icon.png",
            SmokeColor = new Color(0.86f, 0.88f, 0.92f),
            EmissionStrength = new Color(3f, 2.2f, 1.6f)
        };

        internal static readonly CigaretteDefinition SwampMenthols = new CigaretteDefinition
        {
            PrefabName = "CigSwampMenthols",
            DisplayName = "Swamp Menthols",
            Description = "Rolled in guck, dried in more guck. Whatever you just inhaled scares off poison.",
            DefaultRecipe = "Guck:1,Dandelion:2",
            Station = "piece_workbench",
            StationLevel = 2,
            DefaultBurnSeconds = 300f,
            Resists = HitData.DamageType.Poison,
            DefaultResistancePercent = 50f,
            HealthWarning = "Warning: glowing is not a sign of good health.",
            Model = "cig_swamp",
            Icon = "icon_swamp.png",
            SmokeColor = new Color(0.55f, 0.85f, 0.42f),
            EmberColor = new Color(0.4f, 1f, 0.2f),
            BodyGlow = new Color(0.35f, 1f, 0.2f, 1f)
        };

        internal static readonly CigaretteDefinition FrostMenthols = new CigaretteDefinition
        {
            PrefabName = "CigFrostMenthols",
            DisplayName = "Frost Menthols",
            Description = "So minty that the mountain feels warm by comparison. Mind the icicles.",
            DefaultRecipe = "FreezeGland:1,Dandelion:2",
            Station = "piece_workbench",
            StationLevel = 3,
            DefaultBurnSeconds = 300f,
            Resists = HitData.DamageType.Frost,
            DefaultResistancePercent = 50f,
            HealthWarning = "Warning: do not lick.",
            Model = "cig_frost",
            Icon = "icon_frost.png",
            SmokeColor = new Color(0.72f, 0.9f, 1f),
            EmberColor = new Color(0.25f, 0.7f, 1f)
        };

        internal static readonly CigaretteDefinition PlainsReds = new CigaretteDefinition
        {
            PrefabName = "CigPlainsReds",
            DisplayName = "Plains Reds",
            Description = "Full flavor. Full tar. Brings out the fuling in you.",
            DefaultRecipe = "Cloudberry:3,Dandelion:2",
            Station = "piece_workbench",
            StationLevel = 4,
            DefaultBurnSeconds = 300f,
            DefaultStaminaRegenPercent = 60f,
            HealthWarning = "Warning: deathsquitoes are still worse for you. Barely.",
            Model = "cig_plains",
            Icon = "icon_plains.png",
            SmokeColor = new Color(0.8f, 0.76f, 0.72f),
            SmokeDensity = 1.7f,
            EmberColor = new Color(1f, 0.35f, 0.1f)
        };

        internal static readonly CigaretteDefinition YggdrasilCigar = new CigaretteDefinition
        {
            PrefabName = "CigYggdrasilCigar",
            DisplayName = "Yggdrasil Cigar",
            Description = "A slow smoke for dvergr lords and people who say \"notes of oak\". Aged in the sap of the world tree.",
            DefaultRecipe = "Sap:3,Dandelion:4",
            Station = "piece_magetable",
            DefaultBurnSeconds = 600f,
            DefaultEitrRegenPercent = 50f,
            HealthWarning = "Warning: may cause long stories about the old days.",
            Model = "cig_yggdrasil",
            Icon = "icon_yggdrasil.png",
            WornLength = 0.15f,
            SmokeColor = new Color(1f, 0.86f, 0.55f),
            SmokeDensity = 1.3f,
            EmberColor = new Color(1f, 0.7f, 0.25f),
            Sparkles = new Color(1f, 0.8f, 0.35f, 1f)
        };

        internal static readonly CigaretteDefinition[] All = { MeadowsLights, SwampMenthols, FrostMenthols, PlainsReds, YggdrasilCigar };

        internal static CigaretteDefinition Find(ItemDrop.ItemData item)
        {
            if (item == null || item.m_shared == null) return null;
            foreach (CigaretteDefinition definition in All)
            {
                if (item.m_shared.m_name == definition.NameToken) return definition;
            }
            return null;
        }
    }
}
