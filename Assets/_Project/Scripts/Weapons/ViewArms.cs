using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// First-person arms holding the current weapon. The rigged arms model is a child of the camera; every frame, after
    /// the weapon has been posed (WeaponViewPose), each arm is bent with two-bone IK so its hand lands on the weapon's
    /// grip point (WeaponData: right hand on the pistol grip, left hand on the handguard or pump), the hand is turned
    /// to the grip, and the fingers curl around it. One arms model fits every weapon. Settings in ViewArmsConfig.
    ///
    /// Hand rotations in WeaponData describe a "hand frame": z = from the wrist towards the knuckles, y = out of the
    /// palm. The frame is measured from the rig at start, so any similar arms model works.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ViewArms : MonoBehaviour
    {
        [SerializeField] private ViewArmsConfig config;
        [Tooltip("The weapon holder (its local space is the weapon's space).")]
        [SerializeField] private Transform holder;

        private sealed class Finger
        {
            public Transform[] Bones;
            public Quaternion[] Bind;
            public Vector3[] Axis;
        }

        private sealed class Arm
        {
            public Transform Upper, Lower, Hand;
            public Quaternion UpperBind, LowerBind, HandBind;
            /// <summary>Hand frame (z knuckles, y palm) in the wrist bone's local space.</summary>
            public Quaternion HandFrame;
            public float PalmLength;
            /// <summary>Upper arm plus forearm length, unscaled.</summary>
            public float Reach;
            public Finger Index, Thumb;
            public Finger[] Others;
        }

        private Arm right;
        private Arm left;
        private Renderer[] renderers;
        private WeaponData weapon;
        private float gripRadius;
        private WeaponViewPose viewPose;

        /// <summary>The weapon now held (null hides the arms).</summary>
        public void SetWeapon(WeaponData data)
        {
            weapon = data;
        }

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            if (holder != null)
                viewPose = holder.GetComponent<WeaponViewPose>();
            right = BuildArm("R_");
            left = BuildArm("L_");
            if (right == null || left == null)
                Debug.LogWarning("[ViewArms] The arms model is missing expected bones (R_/L_ arm, elbow, wrist); arms stay in their rest pose.");
        }

        private Transform Find(string boneName)
        {
            foreach (Transform bone in GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == boneName)
                    return bone;
            }
            return null;
        }

        private Arm BuildArm(string side)
        {
            Transform upper = Find(side + "arm"), lower = Find(side + "elbow"), hand = Find(side + "wrist");
            Transform middle = Find(side + "middle1"), index = Find(side + "point1"), pinky = Find(side + "pink1");
            if (upper == null || lower == null || hand == null || middle == null || index == null || pinky == null)
                return null;

            // Hand frame from the rig: knuckles direction, and the palm side from which side the thumb is on (pinky to
            // index points to the thumb side; for a right hand, knuckles x thumb side = palm, mirrored for the left).
            // (Using the rest pose finger curl failed: this model's fingers are slightly bent backwards at rest.)
            Vector3 knuckles = middle.position - hand.position;
            Vector3 palm = Vector3.Cross(knuckles, index.position - pinky.position) * (side == "R_" ? 1f : -1f);
            Quaternion frameWorld = Quaternion.LookRotation(knuckles, palm);

            var arm = new Arm
            {
                Upper = upper, Lower = lower, Hand = hand,
                UpperBind = upper.localRotation, LowerBind = lower.localRotation, HandBind = hand.localRotation,
                HandFrame = Quaternion.Inverse(hand.rotation) * frameWorld,
                PalmLength = knuckles.magnitude / Mathf.Max(0.0001f, transform.lossyScale.x),
                Reach = (Vector3.Distance(upper.position, lower.position) + Vector3.Distance(lower.position, hand.position)) / Mathf.Max(0.0001f, transform.lossyScale.x),
            };
            Vector3 palmWorld = frameWorld * Vector3.up;
            arm.Index = BuildFinger(side + "point", palmWorld);
            arm.Thumb = BuildFinger(side + "thumb", palmWorld);
            arm.Others = new[] { BuildFinger(side + "middle", palmWorld), BuildFinger(side + "ring", palmWorld), BuildFinger(side + "pink", palmWorld) };
            return arm;
        }

        /// <summary>Joints 1–3 of a finger, each with the axis that bends it towards the palm.</summary>
        private Finger BuildFinger(string prefix, Vector3 palmWorld)
        {
            var bones = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                bones[i] = Find(prefix + (i + 1));
                if (bones[i] == null)
                    return null;
            }
            Transform tip = Find(prefix + "4");
            var finger = new Finger { Bones = bones, Bind = new Quaternion[3], Axis = new Vector3[3] };
            for (int i = 0; i < 3; i++)
            {
                Transform next = i < 2 ? bones[i + 1] : tip;
                Vector3 along = next != null ? next.position - bones[i].position : bones[i].rotation * Vector3.back;
                Vector3 axis = Vector3.Cross(along, palmWorld);
                if (axis.sqrMagnitude < 1e-10f)
                    axis = bones[i].rotation * Vector3.right;
                finger.Bind[i] = bones[i].localRotation;
                finger.Axis[i] = Quaternion.Inverse(bones[i].rotation) * axis.normalized;
            }
            return finger;
        }

        private void LateUpdate()
        {
            bool show = weapon != null && config != null && holder != null && right != null && left != null;
            foreach (Renderer part in renderers)
                part.enabled = show;
            if (!show)
                return;

            // Each weapon has its own arm settings, blended between its hip and aim poses (Weapon View Tuner); a weapon
            // not set up yet uses the shared defaults.
            bool own = weapon.OwnArmSettings;
            WeaponData.ArmPose pose = weapon.PoseAt(viewPose != null ? viewPose.AimBlend : 0f);
            if (!own)
            {
                pose.Shoulder = config.RootOffset;
                pose.ShoulderRotation = config.RootRotation;
                pose.RightElbow = config.RightElbowHint;
                pose.LeftElbow = config.LeftElbowHint;
            }
            transform.localPosition = pose.Shoulder;
            transform.localRotation = pose.ShoulderRotation;
            transform.localScale = Vector3.one * (own ? weapon.ArmScale : config.Scale);
            gripRadius = own ? weapon.GripRadius : config.GripRadius;

            ReachAssist(pose);

            Transform view = transform.parent;
            Pose(right, pose.RightHand, pose.RightHandRotation, view.TransformDirection(pose.RightElbow), own ? weapon.RightCurl : config.RightCurl);
            Pose(left, pose.LeftHand, pose.LeftHandRotation, view.TransformDirection(pose.LeftElbow), own ? weapon.LeftCurl : config.LeftCurl);
        }

        private void Pose(Arm arm, Vector3 gripLocal, Quaternion handLocal, Vector3 elbowHint, Vector3 curl)
        {
            arm.Upper.localRotation = arm.UpperBind;
            arm.Lower.localRotation = arm.LowerBind;
            arm.Hand.localRotation = arm.HandBind;

            Vector3 wrist = WristTarget(arm, gripLocal, handLocal, out Quaternion handFrame);
            SolveTwoBone(arm.Upper, arm.Lower, arm.Hand, wrist, elbowHint);
            arm.Hand.rotation = handFrame * Quaternion.Inverse(arm.HandFrame);

            Curl(arm.Index, curl.x);
            foreach (Finger finger in arm.Others)
                Curl(finger, curl.y);
            Curl(arm.Thumb, curl.z);
        }

        /// <summary>Where the wrist must be: the palm sits gripRadius away from the grip's middle, the wrist half a palm behind it.</summary>
        private Vector3 WristTarget(Arm arm, Vector3 gripLocal, Quaternion handLocal, out Quaternion handFrame)
        {
            handFrame = holder.rotation * handLocal;
            float palmLength = arm.PalmLength * transform.lossyScale.x;
            Vector3 palmCentre = holder.TransformPoint(gripLocal) - handFrame * Vector3.up * gripRadius;
            return palmCentre - handFrame * Vector3.forward * (palmLength * 0.5f);
        }

        /// <summary>
        /// When a grip is out of an arm's reach (a gun held far out, or moved by sprinting, aiming or recoil), moves the
        /// arms forward just enough to reach it, so the hands always stay on the weapon. The shoulders are out of view.
        /// </summary>
        private void ReachAssist(WeaponData.ArmPose pose)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                float worst = 0f;
                Vector3 direction = Vector3.zero;
                foreach ((Arm arm, Vector3 grip, Quaternion hand) in new[]
                         {
                             (right, pose.RightHand, pose.RightHandRotation),
                             (left, pose.LeftHand, pose.LeftHandRotation),
                         })
                {
                    Vector3 shoulder = arm.Upper.position;
                    Vector3 toWrist = WristTarget(arm, grip, hand, out _) - shoulder;
                    float reach = arm.Reach * transform.lossyScale.x * 0.97f;
                    float deficit = toWrist.magnitude - reach;
                    if (deficit > worst)
                    {
                        worst = deficit;
                        direction = toWrist.normalized;
                    }
                }
                if (worst <= 0.0005f)
                    return;
                transform.position += direction * worst;
            }
        }

        /// <summary>Bends shoulder and elbow so the wrist reaches the target, the elbow towards the hint direction.</summary>
        private static void SolveTwoBone(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 hint)
        {
            Vector3 shoulder = upper.position;
            float upperLength = Vector3.Distance(shoulder, lower.position);
            float lowerLength = Vector3.Distance(lower.position, end.position);
            Vector3 toTarget = target - shoulder;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + 0.001f, upperLength + lowerLength - 0.001f);
            Vector3 direction = toTarget.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(hint, direction);
            if (bend.sqrMagnitude < 1e-8f)
                bend = Vector3.ProjectOnPlane(Vector3.down, direction);
            bend.Normalize();

            float cosAngle = Mathf.Clamp((upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance), -1f, 1f);
            float sinAngle = Mathf.Sqrt(1f - cosAngle * cosAngle);
            Vector3 elbow = shoulder + direction * (upperLength * cosAngle) + bend * (upperLength * sinAngle);

            upper.rotation = Quaternion.FromToRotation(lower.position - shoulder, elbow - shoulder) * upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, shoulder + direction * distance - lower.position) * lower.rotation;
        }

        private static void Curl(Finger finger, float degrees)
        {
            if (finger == null)
                return;
            for (int i = 0; i < finger.Bones.Length; i++)
                finger.Bones[i].localRotation = finger.Bind[i] * Quaternion.AngleAxis(degrees, finger.Axis[i]);
        }
    }
}
