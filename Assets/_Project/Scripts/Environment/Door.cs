using BreakOut08.Audio;
using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// A hinged steel door leaf. This object is the hinge: it sits at the hinge edge inside its wall piece (whose local X
    /// runs along the wall and Z through it) and rotates about Y. It always opens towards the wall's local +Z side; the
    /// building tool turns each door so that side is the corridor or larger room (out of the smaller room).
    /// While open, the leaf does not block whoever opened it, so it never snags or shoves the player; only a closed door
    /// blocks. Placed by the Wall_Door kit pieces.
    /// </summary>
    public class Door : Interactable
    {
        [SerializeField, Range(10f, 170f)] private float openAngle = 95f;
        [SerializeField, Min(0.05f)] private float swingDuration = 0.4f;
        [SerializeField] private bool startOpen;

        private Collider[] leafColliders;
        private Collider passingUser;
        private float currentAngle;
        private float targetAngle;

        private Transform lockedAgainst;
        private Vector3 lockOutside;
        private Vector3 lockWallPoint;

        public bool IsOpen { get; private set; }

        /// <summary>Locked doors cannot be used; the spawn-room door locks once the countdown starts.</summary>
        public bool IsLocked { get; private set; }

        public override string Prompt => IsOpen ? "Close door" : "Open door";

        public override bool CanInteract => base.CanInteract && !IsLocked;

        /// <summary>
        /// Locks the door. If it is open, it closes only once <paramref name="watch"/> (the player) is on the
        /// <paramref name="outside"/> side of the wall and clear of the door's swing, so it never sweeps into them and
        /// never shuts them back in (stepping back through just keeps it open until they leave again).
        /// </summary>
        public void LockWhenClear(Transform watch, Vector3 outside)
        {
            IsLocked = true;
            lockedAgainst = watch;
            outside.y = 0f;
            lockOutside = outside.sqrMagnitude > 0.001f ? outside.normalized : Vector3.zero;
            lockWallPoint = transform.parent != null ? transform.parent.position : transform.position;
        }

        private bool WatchedIsOutAndClear()
        {
            if (lockedAgainst == null)
                return true;
            Vector3 offset = lockedAgainst.position - lockWallPoint;
            offset.y = 0f;
            if (lockOutside == Vector3.zero)
                return offset.magnitude > 2.2f;
            return Vector3.Dot(offset, lockOutside) > 2.2f;
        }

        // A negative angle swings the leaf towards the wall's local +Z side.
        private float OpenAngle => -openAngle;

        private void Awake()
        {
            leafColliders = GetComponentsInChildren<Collider>(true);
            if (startOpen)
            {
                IsOpen = true;
                currentAngle = targetAngle = OpenAngle;
                transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
            }
        }

        public override void Interact(Transform user)
        {
            if (IsOpen)
                Close();
            else
                Open(user);
        }

        /// <summary>Opens the door; <paramref name="user"/>'s collider passes through the leaf until it is closed again.</summary>
        public void Open(Transform user)
        {
            if (user != null && user.TryGetComponent(out Collider userCollider))
                SetPassThrough(userCollider);
            targetAngle = OpenAngle;
            IsOpen = true;
            SoundSystem.Play(SoundCue.DoorOpen, transform.position + Vector3.up);
        }

        public void Close()
        {
            targetAngle = 0f;
            IsOpen = false;
        }

        private void Update()
        {
            if (IsLocked && IsOpen && WatchedIsOutAndClear())
                Close();
            if (Mathf.Approximately(currentAngle, targetAngle))
                return;

            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, openAngle / swingDuration * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
            if (!IsOpen && Mathf.Approximately(currentAngle, 0f))
            {
                SetPassThrough(null);
                SoundSystem.Play(SoundCue.DoorClose, transform.position + Vector3.up);
            }
        }

        private void SetPassThrough(Collider user)
        {
            if (passingUser == user)
                return;
            if (passingUser != null)
                SetIgnored(passingUser, false);
            passingUser = user;
            if (passingUser != null)
                SetIgnored(passingUser, true);
        }

        private void SetIgnored(Collider user, bool ignore)
        {
            foreach (Collider leaf in leafColliders)
            {
                if (leaf != null && leaf.enabled)
                    Physics.IgnoreCollision(leaf, user, ignore);
            }
        }
    }
}
