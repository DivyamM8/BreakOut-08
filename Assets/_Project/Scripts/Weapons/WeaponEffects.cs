using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// Shooting effects: a muzzle flash (glowing quad and a short light), brass shells thrown out of the gun, and at
    /// each bullet impact sparks, dust and a bullet hole (holes only on fixed surfaces, not on doors, targets or
    /// enemies). Everything is pooled and made at start, so firing creates no objects. On the player.
    /// </summary>
    public class WeaponEffects : MonoBehaviour
    {
        [SerializeField] private Material flashMaterial;
        [SerializeField] private Material sparkMaterial;
        [SerializeField] private Material dustMaterial;
        [SerializeField] private Material holeMaterial;
        [SerializeField] private Material shellMaterial;
        [SerializeField, Min(0)] private int holeCount = 80;
        [SerializeField, Min(0)] private int shellCount = 24;
        [SerializeField] private Color flashLightColor = new Color(1f, 0.75f, 0.4f);
        [SerializeField, Min(0f)] private float flashLightIntensity = 6f;
        [SerializeField, Min(0.01f)] private float flashSeconds = 0.05f;

        private const int IgnoreRaycastLayer = 2;

        private WeaponData weapon;
        private Transform model;
        private Transform flash;
        private Light flashLight;
        private float flashUntil;
        private float flashSpin;
        private ParticleSystem sparks;
        private ParticleSystem dust;
        private Transform[] holes;
        private int nextHole;
        private Rigidbody[] shells;
        private float[] shellUntil;
        private int nextShell;

        private void Awake()
        {
            Mesh quad = Resources.GetBuiltinResource<Mesh>("Quad.fbx");

            // The flash follows the muzzle but is never parented to the weapon model: swapping weapons destroys the old
            // model, which would destroy the flash with it (and break every later shot).
            flash = new GameObject("Muzzle_Flash").transform;
            flash.SetParent(transform.parent, false);
            var flashRenderer = flash.gameObject.AddComponent<MeshRenderer>();
            flash.gameObject.AddComponent<MeshFilter>().sharedMesh = quad;
            flashRenderer.sharedMaterial = flashMaterial;
            flashRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flashRenderer.renderingLayerMask = uint.MaxValue;
            flashLight = new GameObject("Light").AddComponent<Light>();
            flashLight.transform.SetParent(flash, false);
            flashLight.type = LightType.Point;
            flashLight.color = flashLightColor;
            flashLight.intensity = flashLightIntensity;
            flashLight.range = 6f;
            flashLight.shadows = LightShadows.None;
            flash.gameObject.SetActive(false);

            sparks = MakeParticles("Impact_Sparks", sparkMaterial, 0.15f, 0.03f);
            dust = MakeParticles("Impact_Dust", dustMaterial, 0.6f, 0.12f);

            holes = new Transform[holeCount];
            for (int i = 0; i < holeCount; i++)
            {
                var hole = new GameObject("Bullet_Hole");
                hole.transform.SetParent(transform.parent, false);
                hole.AddComponent<MeshFilter>().sharedMesh = quad;
                var renderer = hole.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = holeMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.renderingLayerMask = uint.MaxValue;
                hole.SetActive(false);
                holes[i] = hole.transform;
            }

            shells = new Rigidbody[shellCount];
            shellUntil = new float[shellCount];
            for (int i = 0; i < shellCount; i++)
            {
                GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shell.name = "Shell";
                shell.layer = IgnoreRaycastLayer;
                shell.transform.SetParent(transform.parent, false);
                shell.transform.localScale = new Vector3(0.012f, 0.012f, 0.035f);
                var renderer = shell.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = shellMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.renderingLayerMask = uint.MaxValue;
                var shellBody = shell.AddComponent<Rigidbody>();
                shellBody.mass = 0.01f;
                shellBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                // Shells start inside the player's capsule; they must not collide with the player.
                if (TryGetComponent(out CharacterController player))
                    Physics.IgnoreCollision(shell.GetComponent<Collider>(), player);
                shell.SetActive(false);
                shells[i] = shellBody;
            }
        }

        private ParticleSystem MakeParticles(string systemName, Material material, float lifetime, float size)
        {
            var holderObject = new GameObject(systemName);
            holderObject.transform.SetParent(transform.parent, false);
            var system = holderObject.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSize = size;
            main.gravityModifier = 1f;
            main.maxParticles = 600;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystem.SizeOverLifetimeModule shrink = system.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = holderObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.renderingLayerMask = uint.MaxValue;
            system.Play();
            return system;
        }

        /// <summary>The weapon now in the hands and its model (for the muzzle and the ejection port).</summary>
        public void SetWeapon(WeaponData data, Transform weaponModel)
        {
            weapon = data;
            model = weaponModel;
        }

        /// <summary>Muzzle flash and a shell, for one shot.</summary>
        public void Fire()
        {
            if (weapon == null || model == null)
                return;
            float size = weapon.Pellets > 1 ? 0.3f : 0.18f;
            flash.localScale = new Vector3(size, size, size);
            flashSpin = Random.Range(0f, 360f);
            PlaceFlash();
            flash.gameObject.SetActive(true);
            flashUntil = Time.time + flashSeconds;

            Rigidbody shell = shells.Length > 0 ? shells[nextShell] : null;
            if (shell != null)
            {
                shellUntil[nextShell] = Time.time + 3f;
                nextShell = (nextShell + 1) % shells.Length;
                shell.gameObject.SetActive(true);
                shell.transform.SetPositionAndRotation(model.TransformPoint(weapon.EjectionPort), model.rotation * Quaternion.Euler(0f, 90f, 0f));
                shell.linearVelocity = model.TransformDirection(new Vector3(1.6f, 1.4f, -0.3f) + Random.insideUnitSphere * 0.3f);
                shell.angularVelocity = Random.insideUnitSphere * 20f;
            }
        }

        /// <summary>Sparks, dust and (on fixed surfaces) a bullet hole where a bullet hit.</summary>
        public void Impact(RaycastHit hit, bool hitTarget)
        {
            Vector3 normal = hit.normal;
            Emit(sparks, hit.point, normal, hitTarget ? 3 : 6, 5f, new Color(1f, 0.8f, 0.45f));
            Emit(dust, hit.point, normal, 4, 1.2f, new Color(0.55f, 0.53f, 0.5f, 0.6f));

            if (hitTarget || holes.Length == 0 || hit.rigidbody != null || hit.collider.GetComponentInParent<Core.Interactable>() != null)
                return;
            Transform hole = holes[nextHole];
            nextHole = (nextHole + 1) % holes.Length;
            hole.gameObject.SetActive(true);
            hole.SetPositionAndRotation(hit.point + normal * 0.004f, Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            float size = Random.Range(0.05f, 0.08f);
            hole.localScale = new Vector3(size, size, size);
        }

        private static void Emit(ParticleSystem system, Vector3 point, Vector3 normal, int count, float speed, Color colour)
        {
            var parameters = new ParticleSystem.EmitParams { position = point + normal * 0.02f, startColor = colour, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                parameters.velocity = (normal + Random.insideUnitSphere * 0.8f).normalized * speed * Random.Range(0.4f, 1f);
                system.Emit(parameters, 1);
            }
        }

        /// <summary>Puts the flash at the muzzle, facing the camera.</summary>
        private void PlaceFlash()
        {
            flash.position = model.TransformPoint(weapon.Muzzle + Vector3.forward * 0.03f);
            Camera eye = Camera.main;
            Quaternion facing = eye != null ? Quaternion.LookRotation(flash.position - eye.transform.position) : model.rotation;
            flash.rotation = facing * Quaternion.Euler(0f, 0f, flashSpin);
        }

        private void LateUpdate()
        {
            if (!flash.gameObject.activeSelf)
                return;
            if (Time.time >= flashUntil || model == null || weapon == null)
                flash.gameObject.SetActive(false);
            else
                PlaceFlash();
        }

        private void Update()
        {
            for (int i = 0; i < shells.Length; i++)
            {
                if (shells[i].gameObject.activeSelf && Time.time >= shellUntil[i])
                    shells[i].gameObject.SetActive(false);
            }
        }
    }
}
