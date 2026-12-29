using UnityEngine;

namespace CigarettesWithBuffs
{
    // Sits on the copy of the model in a player's mouth. Runs on every client that can see the player.
    internal sealed class WornCigarette : MonoBehaviour
    {
        internal const float GlowIntensity = 0.7f;
        private const float DrawSeconds = 1.1f;

        // Public so that Unity copies them from the prefab to each worn cig.
        public Vector3 Tip;
        public Vector3 GlowOffset;
        public float SmokeDensity = 1f;

        private ParticleSystem _exhale;
        private Light _glow;
        private float _nextPuff;
        private float _seed;

        private void Awake()
        {
            Transform equipped = transform.Find("equiped");
            if (equipped == null) return;
            _exhale = equipped.Find(SmokeEffects.Exhale)?.GetComponent<ParticleSystem>();
            _glow = equipped.Find(SmokeEffects.Glow)?.GetComponent<Light>();
            _seed = Random.value * 100f;
        }

        private void OnEnable()
        {
            ModConfig.VisualsChanged += Apply;
            Apply();
            _nextPuff = Time.time + Random.Range(2f, 4f);
        }

        private void OnDisable()
        {
            ModConfig.VisualsChanged -= Apply;
        }

        private void Apply()
        {
            CigaretteModel.PlaceInMouth(transform, Tip, GlowOffset);
            Transform equipped = transform.Find("equiped");
            if (equipped == null) return;
            SetRate(equipped.Find(SmokeEffects.Trail), SmokeEffects.TrailRate * SmokeDensity * ModConfig.SmokeAmount.Value);
            SetRate(equipped.Find(SmokeEffects.Haze), SmokeEffects.HazeRate * SmokeDensity * ModConfig.HazeAmount.Value);
            SetRate(equipped.Find(SmokeEffects.Sparkle), SmokeEffects.SparkleRate * ModConfig.SmokeAmount.Value);
            SetRate(equipped.Find(SmokeEffects.Embers), SmokeEffects.EmberRate * ModConfig.SmokeAmount.Value);
        }

        private static void SetRate(Transform system, float rate)
        {
            if (system == null) return;
            var emission = system.GetComponent<ParticleSystem>().emission;
            emission.rateOverTime = rate;
        }

        private void Update()
        {
            float untilPuff = _nextPuff - Time.time;
            if (_glow != null)
            {
                // The tip flares up while drawing, just before each exhale.
                float draw = untilPuff > 0.3f && untilPuff < 0.3f + DrawSeconds ? 1.8f : 1f;
                float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 2f, _seed);
                _glow.intensity = Mathf.MoveTowards(_glow.intensity, GlowIntensity * draw * flicker, Time.deltaTime * 2f);
            }
            if (untilPuff > 0f) return;

            _nextPuff = Time.time + Random.Range(7f, 13f);
            int count = Mathf.RoundToInt(12f * SmokeDensity * ModConfig.SmokeAmount.Value);
            if (_exhale != null && count > 0) _exhale.Emit(count);
        }
    }
}
