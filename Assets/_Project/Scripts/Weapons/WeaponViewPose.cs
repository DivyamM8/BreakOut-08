using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// Moves the held weapon (this object is a child of the player's camera): from the hip to the aim pose (muzzle on
    /// the crosshair, barrel coming in from the lower right) when aiming,
    /// sways against mouse movement, bobs while walking, kicks back when firing, tilts down while sprinting, dips
    /// while switching or reloading, and pulls back when the muzzle would go into a wall.
    /// PlayerWeapons sets the inputs every frame.
    /// </summary>
    public class WeaponViewPose : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float aimSpeed = 10f;
        [SerializeField, Min(0f)] private float swayAmount = 0.012f;
        [SerializeField, Min(0f)] private float swayLimit = 0.04f;
        [SerializeField, Min(0f)] private float bobAmount = 0.012f;
        [SerializeField, Min(0.1f)] private float bobSpeed = 9f;
        [SerializeField, Min(0.1f)] private float kickRecovery = 14f;
        [Tooltip("Layers the weapon pulls back from (walls).")]
        [SerializeField] private LayerMask wallLayers = ~0;

        private WeaponData weapon;
        private float aim;
        private Vector3 sway;
        private float bobPhase;
        private float kick;
        private float sprint;
        private float pullBack;

        public float Aim { get; set; }
        /// <summary>How far the gun is raised right now, 0 = hip, 1 = aimed (eased). The arms blend their pose with it.</summary>
        public float AimBlend { get; private set; }
        public bool Sprinting { get; set; }
        public float Moving { get; set; }
        public Vector2 LookDelta { get; set; }
        /// <summary>0 = raised, 1 = fully lowered out of view.</summary>
        public float Lowered { get; set; }

        public void SetWeapon(WeaponData data)
        {
            weapon = data;
            kick = 0f;
        }

        public void Kick(float distance)
        {
            kick = Mathf.Min(kick + distance, distance * 2.5f);
        }

        /// <summary>
        /// Makes a weapon model suitable for first-person view: no shadows, no colliders, and lit by the lamps of
        /// whichever floor the player is on (all rendering layers).
        /// </summary>
        public static void PrepareForView(GameObject model)
        {
            foreach (Collider part in model.GetComponentsInChildren<Collider>(true))
                Destroy(part);
            foreach (Renderer part in model.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                part.receiveShadows = false;
                part.renderingLayerMask = uint.MaxValue;
            }
        }

        private void LateUpdate()
        {
            if (weapon == null)
                return;
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
                return;

            aim = Mathf.MoveTowards(aim, Aim, aimSpeed * deltaTime);
            float smoothAim = aim * aim * (3f - 2f * aim);
            AimBlend = smoothAim;
            sprint = Mathf.MoveTowards(sprint, Sprinting ? 1f : 0f, 6f * deltaTime);
            kick = Mathf.MoveTowards(kick, 0f, kickRecovery * kick * deltaTime + 0.01f * deltaTime);

            // Sway lags behind the mouse; smaller while aiming.
            float swayScale = Mathf.Lerp(1f, 0.25f, smoothAim);
            Vector3 targetSway = new Vector3(-LookDelta.x, -LookDelta.y, 0f) * swayAmount * swayScale;
            targetSway = Vector3.ClampMagnitude(targetSway, swayLimit);
            sway = Vector3.Lerp(sway, targetSway, 8f * deltaTime);

            bobPhase += deltaTime * bobSpeed * (Sprinting ? 1.4f : 1f) * Mathf.Max(0.2f, Moving);
            float bobScale = Moving * Mathf.Lerp(1f, 0.15f, smoothAim) * (Sprinting ? 1.8f : 1f);
            var bob = new Vector3(Mathf.Cos(bobPhase) * bobAmount, -Mathf.Abs(Mathf.Sin(bobPhase)) * bobAmount, 0f) * bobScale;

            // Pull back when something is right in front of the muzzle.
            float reach = weapon.HipPosition.z + 0.35f;
            float wanted = 0f;
            if (Physics.Raycast(transform.parent.position, transform.parent.forward, out RaycastHit hit, reach, wallLayers, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Clamp01((reach - hit.distance) / reach);
            pullBack = Mathf.MoveTowards(pullBack, wanted, 4f * deltaTime);

            Vector3 position = Vector3.Lerp(weapon.HipPosition, weapon.AimPosition, smoothAim);
            position += sway + bob;
            position.z -= kick + pullBack * 0.25f;
            position += new Vector3(-0.04f, -0.05f, -0.03f) * sprint;
            position += Vector3.down * (0.35f * Lowered) + Vector3.down * (0.08f * pullBack);

            Quaternion rotation = Quaternion.Slerp(weapon.HipRotation, weapon.AimRotation, smoothAim) * Quaternion.Euler(
                -kick * (60f - 40f * smoothAim) + sprint * 18f + Lowered * 35f + pullBack * 25f + sway.y * 200f,
                -sprint * 25f + sway.x * 200f,
                sway.x * 120f * (1f - smoothAim));
            transform.localPosition = position;
            transform.localRotation = rotation;
        }
    }
}
