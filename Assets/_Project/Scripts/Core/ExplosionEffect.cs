using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// One explosion for the escape ending, made of particles at runtime: a fire burst that swells and fades, a cloud
    /// of dark smoke that rises, flying sparks that fall back down, and an orange light flash. Uses the Fire and Smoke
    /// particle materials (from the Fire and Smoke prefabs). Destroys itself when done.
    /// </summary>
    public class ExplosionEffect : MonoBehaviour
    {
        private const float Lifetime = 9f;

        private Light flash;
        private float flashIntensity;
        private float elapsed;

        /// <summary>Creates an explosion at a point; scale 1 is about 12 m across.</summary>
        public static ExplosionEffect Spawn(Vector3 position, Material fire, Material smoke, float scale)
        {
            var root = new GameObject("Explosion");
            root.transform.position = position;
            var effect = root.AddComponent<ExplosionEffect>();

            if (fire != null)
            {
                Burst(root.transform, "Fire", fire, 45, scale,
                      lifetime: new Vector2(0.6f, 1.4f), speed: new Vector2(5f, 14f), size: new Vector2(4f, 9f), gravity: -0.15f, radius: 1.5f,
                      colours: new[] { new GradientColorKey(new Color(1f, 0.97f, 0.8f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0.25f),
                                       new GradientColorKey(new Color(0.7f, 0.18f, 0.04f), 0.65f), new GradientColorKey(new Color(0.15f, 0.04f, 0.02f), 1f) },
                      alphas: new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) },
                      sizeCurve: new Vector2(0.5f, 1.4f), drag: 0.35f, stretch: false);
                Burst(root.transform, "Sparks", fire, 70, scale,
                      lifetime: new Vector2(1f, 2.4f), speed: new Vector2(14f, 32f), size: new Vector2(0.25f, 0.6f), gravity: 1.2f, radius: 1f,
                      colours: new[] { new GradientColorKey(new Color(1f, 0.85f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.08f), 1f) },
                      alphas: new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) },
                      sizeCurve: new Vector2(1f, 0.4f), drag: 0.05f, stretch: true);
            }
            if (smoke != null)
            {
                ParticleSystem cloud = Burst(root.transform, "Smoke", smoke, 22, scale,
                      lifetime: new Vector2(4.5f, 7.5f), speed: new Vector2(2.5f, 7f), size: new Vector2(7f, 13f), gravity: -0.08f, radius: 2f,
                      colours: new[] { new GradientColorKey(new Color(0.25f, 0.2f, 0.18f), 0f), new GradientColorKey(new Color(0.55f, 0.52f, 0.5f), 1f) },
                      alphas: new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.08f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) },
                      sizeCurve: new Vector2(0.6f, 2f), drag: 0.25f, stretch: false);
                // The smoke comes slightly after the fire, so the fire is seen first.
                ParticleSystem.MainModule main = cloud.main;
                main.startDelay = 0.15f;
            }

            var lightObject = new GameObject("Flash");
            lightObject.transform.SetParent(root.transform, false);
            lightObject.transform.localPosition = Vector3.up * 3f * scale;
            effect.flash = lightObject.AddComponent<Light>();
            effect.flash.type = LightType.Point;
            effect.flash.color = new Color(1f, 0.55f, 0.2f);
            effect.flash.range = 55f * scale;
            effect.flash.shadows = LightShadows.None;
            effect.flashIntensity = 80f * scale;
            effect.flash.intensity = effect.flashIntensity;
            return effect;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (flash != null)
            {
                float fade = Mathf.Clamp01(1f - elapsed / 1.6f);
                flash.intensity = flashIntensity * fade * fade * (0.85f + 0.15f * Mathf.PerlinNoise(elapsed * 20f, 0f));
            }
            if (elapsed >= Lifetime)
                Destroy(gameObject);
        }

        private static ParticleSystem Burst(Transform parent, string partName, Material material, int count, float scale,
                                            Vector2 lifetime, Vector2 speed, Vector2 size, float gravity, float radius,
                                            GradientColorKey[] colours, GradientAlphaKey[] alphas, Vector2 sizeCurve, float drag, bool stretch)
        {
            var partObject = new GameObject(partName);
            partObject.transform.SetParent(parent, false);
            var particles = partObject.AddComponent<ParticleSystem>();
            // A new particle system starts playing at once; it must be stopped before its duration can be set.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.duration = 1f;
            main.loop = false;
            main.playOnAwake = false;
            main.maxParticles = count;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x * scale, speed.y * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x * scale, size.y * scale);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = Color.white;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            shape.radius = radius * scale;

            var gradient = new Gradient();
            gradient.SetKeys(colours, alphas);
            ParticleSystem.ColorOverLifetimeModule colour = particles.colorOverLifetime;
            colour.enabled = true;
            colour.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystem.SizeOverLifetimeModule growth = particles.sizeOverLifetime;
            growth.enabled = true;
            growth.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, sizeCurve.x, 1f, sizeCurve.y));

            ParticleSystem.LimitVelocityOverLifetimeModule slow = particles.limitVelocityOverLifetime;
            slow.enabled = drag > 0f;
            slow.drag = drag;
            slow.multiplyDragByParticleSize = false;

            var particleRenderer = partObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = material;
            particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            particleRenderer.renderMode = stretch ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
            if (stretch)
                particleRenderer.velocityScale = 0.06f;

            particles.Play();
            return particles;
        }
    }
}
