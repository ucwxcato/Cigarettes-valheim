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
        internal float DefaultRunStaminaPercent;
        internal float DefaultSneakPercent;
        internal float DefaultCarryWeight;
        internal float DefaultSkillPercent;
        internal float DefaultFallDamagePercent;

        // Pipes only. The herb that fills the bowl, written like a recipe. Null for the empty pipe.
        internal string DefaultHerb;

        // Looks. Model is the name of the embedded files, made by scripts/convert-model.py.
        internal string Model;
        internal string Icon;
        internal float WornLength = 0.115f;
        // Cigs are drawn a little thick so they can be seen from the game camera.
        internal float Thickness = 1.5f;
        // Where the smoke starts, in units of the model's length. Null means the far end.
        internal Vector3? Ember;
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
        internal ConfigEntry<string> Herb;
        // Null for cigs that don't have the bonus.
        internal ConfigEntry<float> StaminaRegenPercent;
        internal ConfigEntry<float> EitrRegenPercent;
        internal ConfigEntry<float> ResistancePercent;
        internal ConfigEntry<float> RunStaminaPercent;
        internal ConfigEntry<float> SneakPercent;
        internal ConfigEntry<float> CarryWeight;
        internal ConfigEntry<float> SkillPercent;
        internal ConfigEntry<float> FallDamagePercent;

        internal bool IsPipe => Model == PipeModel;
        // The empty pipe is worn like the others, but gives no smoke or buff and never runs out.
        internal bool Burns => !IsPipe || DefaultHerb != null;
        // Filled pipes are made by putting a herb in the empty one.
        internal bool IsCrafted => DefaultRecipe != null;

        private const string PipeModel = "pipe";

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

        internal static readonly CigaretteDefinition EmptyPipe = Pipe(new CigaretteDefinition
        {
            PrefabName = "CigPipe",
            DisplayName = "Carved Pipe",
            Description = "A carved pipe with an empty bowl. Drag dandelions, thistle, barley, cloudberries or magecap onto it to fill it.",
            DefaultRecipe = "FineWood:5,BoneFragments:2",
            Station = "piece_workbench",
            StationLevel = 2,
            HealthWarning = "Warning: makes everything you say sound wise.",
            Icon = "icon_pipe.png",
            EmissionStrength = Color.black
        });

        internal static readonly CigaretteDefinition DandelionPipe = Pipe(new CigaretteDefinition
        {
            PrefabName = "CigPipeDandelion",
            DisplayName = "Dandelion Pipe",
            Description = "Light and breezy. Your legs feel like someone else's, and theirs aren't tired.",
            DefaultHerb = "Dandelion:3",
            DefaultRunStaminaPercent = 20f,
            HealthWarning = "Warning: running while smoking impresses nobody.",
            Icon = "icon_pipe_dandelion.png",
            SmokeColor = new Color(0.88f, 0.88f, 0.84f)
        });

        internal static readonly CigaretteDefinition ThistlePipe = Pipe(new CigaretteDefinition
        {
            PrefabName = "CigPipeThistle",
            DisplayName = "Thistle Pipe",
            Description = "A quiet smoke for quiet people. Somehow nobody notices the blue cloud.",
            DefaultHerb = "Thistle:3",
            DefaultSneakPercent = 30f,
            HealthWarning = "Warning: remove the prickly bits first.",
            Icon = "icon_pipe_thistle.png",
            SmokeColor = new Color(0.5f, 0.68f, 1f),
            EmberColor = new Color(0.3f, 0.55f, 1f)
        });

        internal static readonly CigaretteDefinition BarleyPipe = Pipe(new CigaretteDefinition
        {
            PrefabName = "CigPipeBarley",
            DisplayName = "Barley Pipe",
            Description = "Tastes like toast. Puts some bread on your bones and some rocks in your bag.",
            DefaultHerb = "Barley:3",
            DefaultCarryWeight = 50f,
            HealthWarning = "Warning: lift with your knees, not with your lungs.",
            Icon = "icon_pipe_barley.png",
            SmokeColor = new Color(1f, 0.86f, 0.5f),
            EmberColor = new Color(1f, 0.65f, 0.2f)
        });

        internal static readonly CigaretteDefinition CloudberryPipe = Pipe(new CigaretteDefinition
        {
            PrefabName = "CigPipeCloudberry",
            DisplayName = "Cloudberry Pipe",
            Description = "Sweet, sticky and good for thinking. Every mistake becomes a lesson.",
            DefaultHerb = "Cloudberry:3",
            DefaultSkillPercent = 20f,
            HealthWarning = "Warning: you only feel smarter.",
            Icon = "icon_pipe_cloudberry.png",
            SmokeColor = new Color(1f, 0.66f, 0.4f),
            EmberColor = new Color(1f, 0.4f, 0.1f)
        });

        internal static readonly CigaretteDefinition MagecapPipe = Pipe(new CigaretteDefinition
        {
            PrefabName = "CigPipeMagecap",
            DisplayName = "Magecap Pipe",
            Description = "The ground is a suggestion. A firm one, but still.",
            DefaultHerb = "MushroomMagecap:3",
            DefaultFallDamagePercent = 50f,
            HealthWarning = "Warning: you can't fly. Please stop trying.",
            Icon = "icon_pipe_magecap.png",
            SmokeColor = new Color(0.76f, 0.5f, 1f),
            EmberColor = new Color(0.7f, 0.3f, 1f)
        });

        internal static readonly CigaretteDefinition[] All =
        {
            MeadowsLights, SwampMenthols, FrostMenthols, PlainsReds, YggdrasilCigar,
            EmptyPipe, DandelionPipe, ThistlePipe, BarleyPipe, CloudberryPipe, MagecapPipe
        };

        private static CigaretteDefinition Pipe(CigaretteDefinition pipe)
        {
            pipe.Model = PipeModel;
            pipe.WornLength = 0.21f;
            pipe.Thickness = 1f;
            // Printed by scripts/convert-pipe.py.
            pipe.Ember = new Vector3(0.065f, -0.329f, 0.883f);
            pipe.DefaultBurnSeconds = 600f;
            // The pipe's glow texture is grey, so each filling gives it a color.
            if (pipe.DefaultHerb != null) pipe.EmissionStrength = pipe.EmberColor * 2.4f;
            return pipe;
        }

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
