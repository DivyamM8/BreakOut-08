using BreakOut08.Player;
using UnityEngine;

namespace BreakOut08.Audio
{
    /// <summary>
    /// The player's footsteps: one step per stride (walk, sprint and crouch strides and volumes from AudioConfig), on
    /// the surface below (terrain: grass; the helipad: metal; everything else: concrete), plus a landing thud after a
    /// fall, louder after a longer one. Added to the player prefab by BreakOut08 > Phase 13 > Set Up Sound.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(FirstPersonController))]
    public class FootstepAudio : MonoBehaviour
    {
        private enum Surface { Concrete, Grass, Metal }

        [Tooltip("Seconds in the air before touching down counts as a landing.")]
        [SerializeField, Min(0f)] private float landingAirTime = 0.3f;

        private CharacterController body;
        private FirstPersonController mover;
        private float distance;
        private float airTime;
        private float fallSpeed;

        private void Awake()
        {
            body = GetComponent<CharacterController>();
            mover = GetComponent<FirstPersonController>();
        }

        private void Update()
        {
            AudioConfig config = SoundSystem.Instance != null ? SoundSystem.Instance.Config : null;
            if (config == null || !mover.enabled || !body.enabled)
                return;

            Vector3 velocity = body.velocity;
            if (!mover.IsGrounded)
            {
                airTime += Time.deltaTime;
                fallSpeed = Mathf.Max(fallSpeed, -velocity.y);
                return;
            }

            if (airTime >= landingAirTime)
            {
                float strength = Mathf.Clamp01(fallSpeed / 9f);
                SoundSystem.PlayFlat(config.Landings, config.LandingLevel * config.FootstepVolume * (0.45f + 0.55f * strength), 0.05f, config.FootstepPitch);
                Step(config, 0.8f);
                distance = 0f;
            }
            airTime = 0f;
            fallSpeed = 0f;

            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            if (speed < 0.3f)
                return;
            distance += speed * Time.deltaTime;
            float stride = mover.IsCrouched ? config.CrouchStride : mover.IsSprinting ? config.SprintStride : config.WalkStride;
            if (distance < stride)
                return;
            distance = 0f;
            float loudness = mover.IsCrouched ? config.CrouchStepVolume : mover.IsSprinting ? config.SprintStepVolume : config.WalkStepVolume;
            Step(config, loudness);
        }

        private void Step(AudioConfig config, float loudness)
        {
            AudioClip[] clips = SurfaceBelow() switch
            {
                Surface.Grass => config.GrassSteps,
                Surface.Metal => config.MetalSteps,
                _ => config.ConcreteSteps,
            };
            SoundSystem.PlayFlat(clips, config.FootstepVolume * loudness, 0.06f, config.FootstepPitch);
        }

        private Surface SurfaceBelow()
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 0.8f, ~0, QueryTriggerInteraction.Ignore))
                return Surface.Concrete;
            if (hit.collider is TerrainCollider)
                return Surface.Grass;
            for (Transform part = hit.collider.transform; part != null; part = part.parent)
            {
                if (part.name.StartsWith("Helipad"))
                    return Surface.Metal;
            }
            return Surface.Concrete;
        }
    }
}
