using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Shape of the island and the night setup. Used by BreakOut08 > Phase 5 > Build Island and Apply Night Setup.
    /// Heights are world Y; the B2 floor is at the building origin's Y.
    /// </summary>
    [CreateAssetMenu(fileName = "IslandConfig", menuName = "BreakOut08/Island Config")]
    public class IslandConfig : ScriptableObject
    {
        [Header("Terrain")]
        [Tooltip("Side length of the square terrain (m). With a heightmap resolution of size + 1, one sample per metre.")]
        [SerializeField, Min(128)] private int terrainSize = 512;
        [Tooltip("World Y of the lowest possible terrain point.")]
        [SerializeField] private float terrainBaseHeight = -40f;
        [SerializeField, Min(10f)] private float terrainHeightRange = 100f;
        [Tooltip("Offset of the island centre from the building centre (m). Positive Z leaves room for the G4 plateau.")]
        [SerializeField] private Vector2 islandCentreOffset = new Vector2(0f, 20f);

        [Header("Levels")]
        [SerializeField] private float seaLevel = -12f;
        [SerializeField] private float seabedLevel = -35f;
        [Tooltip("Floor index (0 = B2) whose floor is at ground level around the building. 2 = G1.")]
        [SerializeField, Min(0)] private int groundFloorIndex = 2;
        [Tooltip("Floor index of the G4 yard. The plateau beside the building is at this floor's level. 5 = G4.")]
        [SerializeField, Min(0)] private int plateauFloorIndex = 5;
        [Tooltip("How far the ground sits below the floor surface, so roof slabs and ground never overlap exactly.")]
        [SerializeField, Min(0f)] private float groundBelowFloor = 0.05f;

        [Header("Island shape (m)")]
        [SerializeField, Min(50f)] private float islandRadiusX = 170f;
        [SerializeField, Min(50f)] private float islandRadiusZ = 145f;
        [Tooltip("Width of the cliff band between the land and the sea.")]
        [SerializeField, Min(5f)] private float cliffWidth = 28f;
        [Tooltip("How much the coastline wobbles, relative to the island radius.")]
        [SerializeField, Range(0f, 0.4f)] private float coastNoise = 0.16f;
        [Tooltip("Flat ground kept around the building before the land starts to roll.")]
        [SerializeField, Min(0f)] private float padMargin = 30f;
        [SerializeField, Min(0f)] private float hillHeight = 4f;

        [Header("G4 plateau (m)")]
        [Tooltip("Gap between the building's north wall and the plateau edge; a bridge crosses it in the G4 phase.")]
        [SerializeField, Min(0f)] private float plateauGap = 6f;
        [SerializeField, Min(10f)] private float plateauDepth = 60f;
        [Tooltip("Extra width beyond the building on the plateau's east and west sides.")]
        [SerializeField, Min(0f)] private float plateauSideMargin = 10f;
        [Tooltip("Slope width on the plateau's outer sides. The side facing the building is a steep drop.")]
        [SerializeField, Min(1f)] private float plateauSlopeWidth = 18f;

        [Header("Moonlight")]
        [SerializeField] private Vector3 moonRotation = new Vector3(28f, 205f, 0f);
        [SerializeField] private Color moonColor = new Color(0.7f, 0.78f, 0.95f);
        [SerializeField, Min(0f)] private float moonIntensity = 1f;

        [Header("Atmosphere")]
        [SerializeField] private Color fogColor = new Color(0.045f, 0.06f, 0.085f);
        [SerializeField, Min(0f)] private float fogDensity = 0.0035f;
        [SerializeField] private Color ambientSky = new Color(0.16f, 0.19f, 0.27f);
        [SerializeField] private Color ambientEquator = new Color(0.1f, 0.12f, 0.16f);
        [SerializeField] private Color ambientGround = new Color(0.04f, 0.04f, 0.045f);

        public int TerrainSize => terrainSize;
        public float TerrainBaseHeight => terrainBaseHeight;
        public float TerrainHeightRange => terrainHeightRange;
        public Vector2 IslandCentreOffset => islandCentreOffset;
        public float SeaLevel => seaLevel;
        public float SeabedLevel => seabedLevel;
        public int GroundFloorIndex => groundFloorIndex;
        public int PlateauFloorIndex => plateauFloorIndex;
        public float GroundBelowFloor => groundBelowFloor;
        public float IslandRadiusX => islandRadiusX;
        public float IslandRadiusZ => islandRadiusZ;
        public float CliffWidth => cliffWidth;
        public float CoastNoise => coastNoise;
        public float PadMargin => padMargin;
        public float HillHeight => hillHeight;
        public float PlateauGap => plateauGap;
        public float PlateauDepth => plateauDepth;
        public float PlateauSideMargin => plateauSideMargin;
        public float PlateauSlopeWidth => plateauSlopeWidth;
        public Vector3 MoonRotation => moonRotation;
        public Color MoonColor => moonColor;
        public float MoonIntensity => moonIntensity;
        public Color FogColor => fogColor;
        public float FogDensity => fogDensity;
        public Color AmbientSky => ambientSky;
        public Color AmbientEquator => ambientEquator;
        public Color AmbientGround => ambientGround;
    }
}
