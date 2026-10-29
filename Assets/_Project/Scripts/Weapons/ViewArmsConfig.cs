using UnityEngine;

namespace BreakOut08.Weapons
{
    /// <summary>
    /// Settings for the first-person arms (Config/ViewArms.asset). Read every frame, so they can be tuned in Play Mode
    /// (changes to this asset made in Play Mode are kept). Positions and directions are relative to the camera
    /// (x right, y up, z forward).
    /// </summary>
    [CreateAssetMenu(fileName = "ViewArms", menuName = "BreakOut08/View Arms Config")]
    public class ViewArmsConfig : ScriptableObject
    {
        [Header("Placement")]
        [Tooltip("Size of the arms model (1 = as imported).")]
        [SerializeField, Range(0.5f, 2f)] private float scale = 1.25f;
        [Tooltip("Where the arms model's origin sits, relative to the camera (moves both shoulders).")]
        [SerializeField] private Vector3 rootOffset = new Vector3(0f, -0.3f, 0.1f);
        [SerializeField] private Vector3 rootRotation = Vector3.zero;

        [Header("Elbows (direction from the shoulder the elbow bends towards)")]
        [SerializeField] private Vector3 rightElbowHint = new Vector3(0.7f, -1f, -0.2f);
        [SerializeField] private Vector3 leftElbowHint = new Vector3(-0.7f, -1f, -0.1f);

        [Header("Hands")]
        [Tooltip("How far the palm sits from the middle of the grip or handguard (about its radius).")]
        [SerializeField, Range(0f, 0.06f)] private float gripRadius = 0.022f;
        [Tooltip("Extra bend per finger joint, in degrees, for the right hand: index (on the trigger), other fingers, thumb.")]
        [SerializeField] private Vector3 rightCurl = new Vector3(25f, 55f, 15f);
        [Tooltip("Extra bend per finger joint, in degrees, for the left hand: index, other fingers, thumb.")]
        [SerializeField] private Vector3 leftCurl = new Vector3(40f, 45f, 10f);

        public float Scale => scale;
        public Vector3 RootOffset => rootOffset;
        public Quaternion RootRotation => Quaternion.Euler(rootRotation);
        public Vector3 RightElbowHint => rightElbowHint;
        public Vector3 LeftElbowHint => leftElbowHint;
        public float GripRadius => gripRadius;
        public Vector3 RightCurl => rightCurl;
        public Vector3 LeftCurl => leftCurl;
    }
}
