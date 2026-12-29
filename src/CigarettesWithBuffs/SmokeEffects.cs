using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace CigarettesWithBuffs
{
    // Builds the smoke and glow. All of it is local decoration: nothing here is networked or can hurt anyone.
    internal static class SmokeEffects
    {
        internal const string Trail = "trail";
        internal const string Exhale = "exhale";
        internal const string Haze = "haze";
        internal const string Glow = "glow";
        internal const string Sparkle = "sparkle";

        internal const string Embers = "embers";

        internal const float TrailRate = 16f;
        internal const float HazeRate = 1.6f;
        internal const float SparkleRate = 5f;
        internal const float EmberRate = 4f;

        private static Material _thinSmoke;
        private static Material _hazeSmoke;

        internal static void Build(Transform parent, Texture2D puff, CigaretteDefinition cig)
        {
            AddLight(parent, Glow, cig.EmberColor, 0.6f, WornCigarette.GlowIntensity);
            if (cig.BodyGlow.a > 0f)
            {
                // Sits in front of the chest. A light instead of a tint, so it can't leave any color behind.
                Transform body = AddLight(parent, "bodyglow", cig.BodyGlow, 2.2f, 1.1f);
                body.localPosition = new Vector3(0f, -0.35f, 0.45f);
            }
            if (cig.Sparkles.a > 0f) AddSparkles(parent, cig.Sparkles);
            if (cig.FallingEmbers.a > 0f) AddEmbers(parent, cig.FallingEmbers);

            Material template = FindTemplate();
            if (template == null)
            {
                Plugin.Log.LogWarning("No smoke material found in the game. Cigs will burn without smoke.");
                return;
            }
            if (_thinSmoke == null)
            {
                // Soft particles fade out near surfaces. The trail starts right at the face, so it needs a sharp fade.
                _thinSmoke = CopyMaterial(template, puff, "Cigarettes_smoke", 12f);
                _hazeSmoke = CopyMaterial(template, puff, "Cigarettes_haze", 1f);
            }
            AddTrail(parent, cig);
            AddExhale(parent, cig);
            AddHaze(parent, cig);
        }

        internal static void Place(Transform parent, Vector3 filter, Vector3 tip, Vector3 glowOffset)
        {
            Move(parent, Trail, tip);
            Move(parent, Sparkle, tip);
            Move(parent, Embers, tip);
            Move(parent, Glow, tip + glowOffset);
            Move(parent, Exhale, filter + new Vector3(-0.012f, 0f, 0.03f));
        }

        private static void Move(Transform parent, string name, Vector3 position)
        {
            Transform child = parent.Find(name);
            if (child != null) child.localPosition = position;
        }

        // A thin ribbon from the tip that rises, curls, widens and fades.
        private static void AddTrail(Transform parent, CigaretteDefinition cig)
        {
            ParticleSystem ps = NewSystem(parent, Trail, _thinSmoke, 160);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.022f, 0.034f);
            main.startColor = Smoke(cig, 0.5f);
            var emission = ps.emission;
            emission.rateOverTime = TrailRate;
            Rise(ps, 0.26f, 0.36f);
            Curl(ps, 0.13f, 1.3f);
            Grow(ps, 1f, 8f);
            Fade(ps, 0.08f, 0.35f);
        }

        // Emitted in short bursts by WornCigarette.
        private static void AddExhale(Transform parent, CigaretteDefinition cig)
        {
            ParticleSystem ps = NewSystem(parent, Exhale, _thinSmoke, 40);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
            main.startColor = Smoke(cig, 0.3f);
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 9f;
            shape.radius = 0.008f;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 0.1f;
            limit.dampen = 0.07f;
            Rise(ps, 0.04f, 0.1f);
            Curl(ps, 0.08f, 0.9f);
            Grow(ps, 1f, 5.5f);
            Fade(ps, 0.1f, 0.3f);
        }

        // A few large, very faint puffs around the head and shoulders.
        private static void AddHaze(Transform parent, CigaretteDefinition cig)
        {
            ParticleSystem ps = NewSystem(parent, Haze, _hazeSmoke, 14);
            ps.transform.localPosition = new Vector3(0f, 0.02f, 0.1f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startColor = Smoke(cig, 0.07f);
            var emission = ps.emission;
            emission.rateOverTime = HazeRate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;
            Rise(ps, 0.01f, 0.07f);
            Curl(ps, 0.06f, 0.4f);
            Grow(ps, 0.8f, 1.7f);
            Fade(ps, 0.35f, 0.6f);
        }

        // Small bright motes that drift up with the smoke.
        private static void AddSparkles(Transform parent, Color color)
        {
            Material material = SparkleMaterial();
            if (material == null) return;
            ParticleSystem ps = NewSystem(parent, Sparkle, material, 40);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = color;
            var emission = ps.emission;
            emission.rateOverTime = SparkleRate;
            Rise(ps, 0.18f, 0.34f);
            Curl(ps, 0.22f, 1.6f);
            Grow(ps, 1f, 0.3f);
            Fade(ps, 0.15f, 0.6f);
        }

        // Glowing bits that drop off the tip and go out on the way down.
        private static void AddEmbers(Transform parent, Color color)
        {
            Material material = SparkleMaterial();
            if (material == null) return;
            ParticleSystem ps = NewSystem(parent, Embers, material, 24);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            main.startColor = color;
            main.gravityModifier = 0.09f;
            var emission = ps.emission;
            emission.rateOverTime = EmberRate;
            Rise(ps, -0.12f, 0.02f);
            Curl(ps, 0.1f, 1.8f);
            Grow(ps, 1f, 0.35f);
            Fade(ps, 0.05f, 0.7f);
        }

        private static Transform AddLight(Transform parent, string name, Color color, float range, float intensity)
        {
            var go = new GameObject(name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return go.transform;
        }

        private static ParticleSystem NewSystem(Transform parent, string name, Material material, int max)
        {
            var go = new GameObject(name) { layer = parent.gameObject.layer };
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startSpeed = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = max;
            // World space, so the smoke stays behind when the player walks on.
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.enabled = false;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void Rise(ParticleSystem ps, float min, float max)
        {
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // Unity needs all three axes to use the same kind of curve.
            velocity.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
            velocity.y = new ParticleSystem.MinMaxCurve(min, max);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
        }

        private static void Curl(ParticleSystem ps, float strength, float frequency)
        {
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = new ParticleSystem.MinMaxCurve(strength, AnimationCurve.Linear(0f, 0.1f, 1f, 1f));
            noise.frequency = frequency;
            noise.scrollSpeed = 0.25f;
            noise.quality = ParticleSystemNoiseQuality.Medium;
        }

        private static void Grow(ParticleSystem ps, float from, float to)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            float max = Mathf.Max(from, to);
            size.size = new ParticleSystem.MinMaxCurve(max, AnimationCurve.Linear(0f, from / max, 1f, to / max));
        }

        private static void Fade(ParticleSystem ps, float fullAt, float fadeFrom)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fullAt),
                    new GradientAlphaKey(0.7f, fadeFrom), new GradientAlphaKey(0f, 1f)
                });
            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
        }

        private static ParticleSystem.MinMaxGradient Smoke(CigaretteDefinition cig, float alpha)
        {
            Color color = WithAlpha(cig.SmokeColor, alpha);
            return cig.SmokeColor2.HasValue
                ? new ParticleSystem.MinMaxGradient(color, WithAlpha(cig.SmokeColor2.Value, alpha))
                : new ParticleSystem.MinMaxGradient(color);
        }

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private static Material CopyMaterial(Material template, Texture2D puff, string name, float softness)
        {
            var material = new Material(template) { name = name };
            material.SetTexture("_MainTex", puff);
            if (material.HasProperty("_InvFade")) material.SetFloat("_InvFade", softness);
            return material;
        }

        // The torch's smoke reacts to light, so it goes dark at night. The sparkle on dropped items is the fallback.
        private static Material FindTemplate()
        {
            GameObject torch = PrefabManager.Instance.GetPrefab("Torch");
            if (torch != null)
            {
                foreach (ParticleSystemRenderer renderer in torch.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (renderer.name == "Smoke" && renderer.sharedMaterial != null) return renderer.sharedMaterial;
                }
            }
            return SparkleMaterial();
        }

        // The unlit sparkle that vanilla items show while lying on the ground.
        private static Material SparkleMaterial()
        {
            GameObject resin = PrefabManager.Instance.GetPrefab("Resin");
            return resin != null ? resin.GetComponent<ParticleSystemRenderer>()?.sharedMaterial : null;
        }
    }
}
