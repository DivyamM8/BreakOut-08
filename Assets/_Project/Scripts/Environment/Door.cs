using BreakOut08.Core;
using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// A hinged door leaf. This object is the hinge: it sits at the hinge edge inside its wall piece (whose local X runs
    /// along the wall and Z through it) and rotates about Y. Open swings it away from the given position, so it never
    /// swings into whoever opens it. Placed by the Wall_Door kit piece.
    /// </summary>
    public class Door : Interactable
    {
        [SerializeField, Range(10f, 170f)] private float openAngle = 95f;
        [SerializeField, Min(0.05f)] private float swingDuration = 0.4f;
        [SerializeField] private bool startOpen;

        private float currentAngle;
        private float targetAngle;

        public bool IsOpen { get; private set; }

        public override string Prompt => IsOpen ? "Close door" : "Open door";

        private void Awake()
        {
            if (startOpen)
            {
                IsOpen = true;
                currentAngle = targetAngle = openAngle;
                transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
            }
        }

        public override void Interact(Transform user)
        {
            if (IsOpen)
                Close();
            else
                Open(user.position);
        }

        /// <summary>Opens the door, swinging it to the side of the wall away from <paramref name="awayFrom"/>.</summary>
        public void Open(Vector3 awayFrom)
        {
            // A positive angle swings the leaf towards the wall's local -Z side.
            Transform wall = transform.parent != null ? transform.parent : transform;
            bool userOnPositiveSide = wall.InverseTransformPoint(awayFrom).z >= 0f;
            targetAngle = userOnPositiveSide ? openAngle : -openAngle;
            IsOpen = true;
        }

        public void Close()
        {
            targetAngle = 0f;
            IsOpen = false;
        }

        private void Update()
        {
            if (Mathf.Approximately(currentAngle, targetAngle))
                return;

            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, openAngle / swingDuration * Time.deltaTime);
            transform.localRotation = Quaternion.Euler(0f, currentAngle, 0f);
        }
    }
}
