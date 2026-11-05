using UnityEngine;

namespace BreakOut08.Enemies
{
    /// <summary>
    /// Holds the enemy's gun and points it (Phase 17). Sits on the object with the Animator (the character model).
    /// Each frame the gun is placed in front of the chest, pointing at the aim point (or held low while relaxed), and
    /// Humanoid IK pulls the right hand to its grip and the left hand to its handguard, so any gun model fits any
    /// rifle animation. The head and upper body turn towards the aim point. Needs "IK Pass" on the animator layer.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class GuardRig : MonoBehaviour
    {
        [Tooltip("Where the right hand holds the gun, from the chest: right, up, forward (metres, character space).")]
        [SerializeField] private Vector3 gripOffset = new Vector3(0.17f, -0.12f, 0.3f);
        [Tooltip("How far the gun points down while relaxed (degrees).")]
        [SerializeField, Range(0f, 80f)] private float lowReadyAngle = 35f;
        [SerializeField, Range(1f, 30f)] private float aimSpeed = 8f;

        private Animator animator;
        private Transform chest;
        private EnemyGun gun;
        private float aim;
        private bool holding = true;

        /// <summary>World point the gun and head turn towards while aiming.</summary>
        public Vector3 AimPoint { get; set; }
        /// <summary>1 = aiming at AimPoint, 0 = relaxed (gun low).</summary>
        public float AimTarget { get; set; }

        private void Awake()
        {
            animator = GetComponent<Animator>();
            chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (chest == null)
                chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            if (chest == null)
                chest = animator.GetBoneTransform(HumanBodyBones.Spine);
        }

        public void SetGun(EnemyGun held)
        {
            gun = held;
        }

        /// <summary>Stops holding the gun (death): no more IK or look-at.</summary>
        public void LetGo()
        {
            holding = false;
        }

        private void LateUpdate()
        {
            aim = Mathf.MoveTowards(aim, AimTarget, aimSpeed * Time.deltaTime);
            if (!holding || gun == null || chest == null)
                return;

            Transform root = transform;
            Vector3 gripPoint = chest.position + root.right * gripOffset.x + root.up * gripOffset.y + root.forward * gripOffset.z;
            Vector3 relaxed = Quaternion.AngleAxis(lowReadyAngle, root.right) * root.forward;
            Vector3 towardsAim = AimPoint - gripPoint;
            Vector3 direction = towardsAim.sqrMagnitude > 0.01f ? Vector3.Slerp(relaxed, towardsAim.normalized, aim) : relaxed;
            Quaternion rotation = Quaternion.LookRotation(direction, root.up);
            gun.transform.rotation = rotation;
            gun.transform.position = gripPoint - (gun.Grip != null ? rotation * Vector3.Scale(gun.Grip.localPosition, gun.transform.lossyScale) : Vector3.zero);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            float weight = holding && gun != null ? 1f : 0f;
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, gun != null && gun.Grip != null ? weight : 0f);
            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, gun != null && gun.Handguard != null ? weight : 0f);
            if (weight > 0f)
            {
                if (gun.Grip != null)
                    animator.SetIKPosition(AvatarIKGoal.RightHand, gun.Grip.position);
                if (gun.Handguard != null)
                    animator.SetIKPosition(AvatarIKGoal.LeftHand, gun.Handguard.position);
            }
            animator.SetLookAtWeight(holding ? aim : 0f, 0.35f, 0.8f, 1f, 0.6f);
            animator.SetLookAtPosition(AimPoint);
        }
    }
}
