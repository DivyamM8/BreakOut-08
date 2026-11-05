using BreakOut08.Audio;
using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// A gun carried by an enemy (Phase 17; models of their own, never the player's). Its local space has the barrel
    /// along +Z; the points mark the muzzle and where the right hand (pistol grip) and left hand (handguard) hold it.
    /// Shots show a short muzzle flash and play a positional gunshot. When its carrier dies it is dropped and falls.
    /// Built by BreakOut08 > Phase 17 > Set Up Guards.
    /// </summary>
    public class EnemyGun : MonoBehaviour
    {
        [SerializeField] private Transform muzzle;
        [SerializeField] private Transform grip;
        [SerializeField] private Transform handguard;
        [SerializeField] private GameObject flash;
        [SerializeField] private AudioClip[] shots = new AudioClip[0];
        [SerializeField, Min(0.01f)] private float flashSeconds = 0.05f;

        private float flashUntil;

        public Transform Muzzle => muzzle;
        public Transform Grip => grip;
        public Transform Handguard => handguard;

        private void Awake()
        {
            if (flash != null)
                flash.SetActive(false);
        }

        /// <summary>Muzzle flash and gunshot for one shot.</summary>
        public void ShowShot(float volume)
        {
            if (flash != null)
            {
                flash.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                flash.SetActive(true);
                flashUntil = Time.time + flashSeconds;
            }
            if (shots.Length > 0 && muzzle != null)
                SoundSystem.PlayAt(shots, muzzle.position, volume, 45f, 0.06f);
        }

        /// <summary>Lets the gun fall to the floor (its carrier died).</summary>
        public void Drop()
        {
            if (flash != null)
                flash.SetActive(false);
            transform.SetParent(null, true);
            if (!TryGetComponent(out BoxCollider box))
            {
                box = gameObject.AddComponent<BoxCollider>();
                var bounds = new Bounds(Vector3.zero, Vector3.zero);
                bool first = true;
                foreach (Renderer part in GetComponentsInChildren<Renderer>())
                {
                    Bounds local = new Bounds(transform.InverseTransformPoint(part.bounds.center), Vector3.zero);
                    local.Encapsulate(transform.InverseTransformPoint(part.bounds.min));
                    local.Encapsulate(transform.InverseTransformPoint(part.bounds.max));
                    if (first) { bounds = local; first = false; }
                    else bounds.Encapsulate(local);
                }
                box.center = bounds.center;
                box.size = Vector3.Max(bounds.size, new Vector3(0.05f, 0.05f, 0.2f));
            }
            if (!TryGetComponent(out Rigidbody body))
                body = gameObject.AddComponent<Rigidbody>();
            body.mass = 3f;
            body.linearVelocity = Vector3.up * 0.5f;
            enabled = false;
        }

        private void Update()
        {
            if (flash != null && flash.activeSelf && Time.time >= flashUntil)
                flash.SetActive(false);
        }
    }
}
