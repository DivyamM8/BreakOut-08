using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// One floor of the building. The layout itself is a plain text grid (edited in VS Code);
    /// see FloorLayoutParser in the Editor assembly for the format and legend.
    /// </summary>
    [CreateAssetMenu(fileName = "FloorLayout", menuName = "BreakOut08/Floor Layout")]
    public class FloorLayout : ScriptableObject
    {
        [Tooltip("Short ID used in object names, e.g. B2.")]
        [SerializeField] private string floorId = "B2";
        [SerializeField] private string displayName = "Holding Block";
        [Tooltip("Underground floors should not have windows; the builder warns if they do.")]
        [SerializeField] private bool underground;
        [SerializeField] private TextAsset layoutText;

        public string FloorId => floorId;
        public string DisplayName => displayName;
        public bool Underground => underground;
        public TextAsset LayoutText => layoutText;
    }
}
