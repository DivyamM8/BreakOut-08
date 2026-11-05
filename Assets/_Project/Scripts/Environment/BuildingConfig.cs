using System;
using System.Collections.Generic;
using UnityEngine;

namespace BreakOut08.Environment
{
    /// <summary>
    /// Dimensions of the modular prison architecture. The architecture kit prefabs are generated
    /// from these values (BreakOut08 > Phase 2 > Build Architecture Kit). Lives in _Project/Config.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingConfig", menuName = "BreakOut08/Building Config")]
    public class BuildingConfig : ScriptableObject
    {
        /// <summary>An extra layout at a floor's height but outside the floor grid, e.g. the G4 yard on the plateau.</summary>
        [Serializable]
        public class Annex
        {
            public FloorLayout layout;
            [Tooltip("Floor index whose height this area uses (0 = B2). 5 = G4.")]
            [Min(0)] public int floorIndex;
        }

        [Header("Grid (m)")]
        [SerializeField, Min(1f)] private float cellSize = 3f;
        [Tooltip("Distance from one floor surface to the next.")]
        [SerializeField, Min(2.5f)] private float floorHeight = 4f;
        [SerializeField, Min(0.05f)] private float slabThickness = 0.3f;
        [SerializeField, Min(0.05f)] private float wallThickness = 0.2f;
        [Tooltip("World position of grid cell (0, 0) on the lowest floor (B2).")]
        [SerializeField] private Vector3 buildingOrigin = Vector3.zero;

        [Header("Doors (m)")]
        [SerializeField, Min(0.8f)] private float doorWidth = 1.2f;
        [SerializeField, Min(2f)] private float doorHeight = 2.2f;
        [SerializeField, Min(0.01f)] private float doorFrameWidth = 0.08f;

        [Header("Windows (m)")]
        [SerializeField, Min(0.3f)] private float windowWidth = 1.5f;
        [SerializeField, Min(0.3f)] private float windowHeight = 1.5f;
        [SerializeField, Min(0f)] private float windowSillHeight = 1f;
        [Tooltip("Spacing of the steel grille bars over every window (both directions).")]
        [SerializeField, Min(0.08f)] private float windowGrilleSpacing = 0.15f;

        [Header("Cell bars (m)")]
        [SerializeField, Min(0.8f)] private float cellDoorWidth = 1f;
        [Tooltip("Centre-to-centre distance between bars. Keep the gap well below the player's width.")]
        [SerializeField, Min(0.08f)] private float barSpacing = 0.15f;
        [SerializeField, Min(0.01f)] private float barThickness = 0.04f;
        [Tooltip("Opening of the barred gate in front of every stair up.")]
        [SerializeField, Min(0.8f)] private float stairGateWidth = 1.2f;

        [Header("Stairs")]
        [Tooltip("Steps between two floors, split over two flights. Must be even.")]
        [SerializeField, Min(2)] private int stepsPerFloor = 20;
        [SerializeField, Min(0.2f)] private float stepRun = 0.3f;
        [Tooltip("Thickness of each step below its top surface.")]
        [SerializeField, Min(0.05f)] private float stairThickness = 0.25f;
        [SerializeField, Min(0.5f)] private float railingHeight = 1f;
        [Tooltip("Height of the invisible collider on railings, so the player cannot jump over them.")]
        [SerializeField, Min(1f)] private float railingBlockHeight = 2f;

        [Header("Ceiling lamps")]
        [Tooltip("Cold fluorescent white.")]
        [SerializeField] private Color lampColor = new Color(0.86f, 0.93f, 1f);
        [SerializeField, Min(0f)] private float lampIntensity = 4f;
        [Tooltip("Keep this about room-sized: lamps cast no shadows, so a long range shines through walls.")]
        [SerializeField, Min(1f)] private float lampRange = 8f;

        [Header("Prison look (BreakOut08 > Phase 11 > Apply Prison Look)")]
        [Tooltip("Upper interior walls: pale painted concrete.")]
        [SerializeField] private Color wallPaintColor = new Color(0.7f, 0.69f, 0.66f);
        [Tooltip("Lower interior walls: the dark painted band.")]
        [SerializeField] private Color bandPaintColor = new Color(0.2f, 0.27f, 0.25f);
        [Tooltip("Thin line along the top of the band.")]
        [SerializeField] private Color bandTrimColor = new Color(0.1f, 0.12f, 0.11f);
        [Tooltip("Height of the painted band above the floor.")]
        [SerializeField, Min(0.2f)] private float bandHeight = 1f;
        [Tooltip("Outside of the building, yard walls and the roof.")]
        [SerializeField] private Color exteriorConcreteColor = new Color(0.64f, 0.63f, 0.6f);
        [Tooltip("Floors and ceilings (one slab is both).")]
        [SerializeField] private Color floorConcreteColor = new Color(0.4f, 0.4f, 0.41f);
        [Tooltip("Spacing of the joint lines in the floor concrete. Keep it a whole fraction of the cell size.")]
        [SerializeField, Min(0.5f)] private float floorJointSpacing = 1.5f;
        [Tooltip("Doors, frames and bars.")]
        [SerializeField] private Color steelColor = new Color(0.46f, 0.49f, 0.5f);

        [Header("Security equipment (placed by Build Building)")]
        [Tooltip("Every room gets one corner camera; one more for each further this many cells (up to the maximum).")]
        [SerializeField, Min(1)] private int cameraCellsPerCamera = 15;
        [SerializeField, Min(1)] private int cameraMaxPerRoom = 4;
        [Tooltip("Rooms with at least this many cells get ceiling dome (PTZ) cameras, one per this many cells.")]
        [SerializeField, Min(1)] private int domeCellsPerCamera = 25;
        [SerializeField, Min(0)] private int domeMaxPerRoom = 4;
        [Tooltip("Rooms with at least this many cells get a motion detector in a free corner.")]
        [SerializeField, Min(1)] private int motionDetectorMinRoomCells = 6;
        [Tooltip("Red warning strobes along corridor walls per floor.")]
        [SerializeField, Min(0)] private int strobesPerFloor = 6;
        [Tooltip("Industrial sirens per floor, in the largest rooms.")]
        [SerializeField, Min(0)] private int sirensPerFloor = 2;
        [Header("Warning signs (placed by Build Building; '|' starts a new line)")]
        [Tooltip("Stencilled warning signs per floor, on corridor and hall walls. Texts are used in turn.")]
        [SerializeField, Min(0)] private int warningSignsPerFloor = 8;
        [Tooltip("Indoor wall texts. Starting with WARNING or STOP: yellow plate; with RESTRICTED or AUTHORIZED: red plate; otherwise red or yellow stencil (in turn).")]
        [SerializeField] private string[] warningTexts =
        {
            "AUTHORIZED PERSONNEL ONLY",
            "THIS AREA IS UNDER|24-HOUR SURVEILLANCE",
            "WARNING|INMATES MUST BE ESCORTED AT ALL TIMES",
            "CONTRABAND IS A FELONY",
            "RESTRICTED AREA|NO INMATES BEYOND THIS POINT",
            "KEEP HANDS VISIBLE",
            "NO LOITERING",
            "STOP|AWAIT SECURITY CLEARANCE",
            "ALL MOVEMENT IS MONITORED",
            "NO TALKING IN CORRIDORS",
            "WARNING|ASSAULT ON STAFF WILL BE PROSECUTED",
            "STAY BEHIND THE YELLOW LINE",
        };
        [Tooltip("Painted on the floor in front of every stair gate.")]
        [SerializeField] private string gateFloorText = "NO INMATES|BEYOND THIS LINE";
        [Tooltip("Painted on the floor in corridors (two per floor).")]
        [SerializeField] private string corridorFloorText = "STAY IN LINE|KEEP MOVING";
        [Tooltip("Yellow plates on the yard walls and roof stair houses.")]
        [SerializeField] private string outdoorWarningText = "WARNING|LETHAL FORCE AUTHORIZED";
        [SerializeField, Min(0)] private int outdoorWarningSigns = 4;
        [Header("Furnishing (Phase 12; room types are '@room' lines in the layouts)")]
        [Tooltip("Scales how many wall props each room type gets (1 = the type's normal amount).")]
        [SerializeField, Range(0f, 2f)] private float furnishingDensity = 1f;
        [Tooltip("Police barricades per floor, across one side of wide corridors (never closing them).")]
        [SerializeField, Min(0)] private int barricadesPerFloor = 3;

        [Header("Supplies (Phase 15; side rooms by room type, sealed 'supplies' pockets get a bundle)")]
        [Tooltip("Per floor: B2, B1, G1, G2, G3, G4, G5, G6.")]
        [SerializeField] private int[] medkitsPerFloor = { 4, 2, 2, 2, 2, 2, 2, 0 };
        [SerializeField] private int[] primaryAmmoPerFloor = { 4, 2, 2, 2, 2, 2, 2, 0 };
        [SerializeField] private int[] pistolAmmoPerFloor = { 3, 1, 1, 1, 1, 1, 1, 0 };
        [SerializeField] private Color searchlightColor = new Color(0.88f, 0.94f, 1f);
        [SerializeField, Min(0f)] private float searchlightIntensity = 60f;
        [SerializeField, Min(1f)] private float searchlightRange = 55f;
        [Tooltip("Most emergency beacons per floor (stair rooms first, then the largest rooms).")]
        [SerializeField, Min(0)] private int beaconsPerFloor = 6;
        [SerializeField] private Color beaconColor = new Color(1f, 0.03f, 0.02f);
        [SerializeField, Min(0f)] private float beaconIntensity = 20f;
        [SerializeField, Min(1f)] private float beaconRange = 9f;

        [Header("Yard (outdoor layouts)")]
        [SerializeField, Min(1f)] private float yardWallHeight = 4.5f;
        [SerializeField, Min(0.05f)] private float yardWallThickness = 0.4f;
        [SerializeField, Min(1f)] private float yardGateWidth = 2.4f;
        [SerializeField, Min(2f)] private float yardGateHeight = 3.2f;
        [Tooltip("Height of the watchtower roof above its lookout floor.")]
        [SerializeField, Min(2.2f)] private float watchtowerRoofHeight = 3f;
        [SerializeField] private Color floodlightColor = new Color(0.85f, 0.9f, 1f);
        [SerializeField, Min(0f)] private float floodlightIntensity = 20f;
        [SerializeField, Min(1f)] private float floodlightRange = 25f;
        [SerializeField, Range(10f, 170f)] private float floodlightAngle = 110f;
        [SerializeField, Min(2f)] private float floodlightHeight = 6f;

        [Header("Roof")]
        [SerializeField, Min(0.3f)] private float parapetHeight = 1.1f;
        [SerializeField, Min(0.05f)] private float parapetThickness = 0.3f;
        [Tooltip("Side length of the square helipad, centred on its 'X' cell.")]
        [SerializeField, Min(3f)] private float helipadSize = 9f;

        [Header("Floors")]
        [Tooltip("Floor layouts from bottom (B2) to top. Built by BreakOut08 > Build Building.")]
        [SerializeField] private List<FloorLayout> floors = new List<FloorLayout>();
        [Tooltip("Extra areas outside the floor grid, such as the G4 yard. Built together with the floors.")]
        [SerializeField] private List<Annex> annexes = new List<Annex>();

        public float CellSize => cellSize;
        public float FloorHeight => floorHeight;
        public float SlabThickness => slabThickness;
        public float WallThickness => wallThickness;
        public Vector3 BuildingOrigin => buildingOrigin;
        public float DoorWidth => doorWidth;
        public float DoorHeight => doorHeight;
        public float DoorFrameWidth => doorFrameWidth;
        public float WindowWidth => windowWidth;
        public float WindowHeight => windowHeight;
        public float WindowSillHeight => windowSillHeight;
        public float WindowGrilleSpacing => windowGrilleSpacing;
        public float CellDoorWidth => cellDoorWidth;
        public float BarSpacing => barSpacing;
        public float BarThickness => barThickness;
        public float StairGateWidth => stairGateWidth;
        public int StepsPerFloor => stepsPerFloor;
        public float StepRun => stepRun;
        public float StairThickness => stairThickness;
        public float RailingHeight => railingHeight;
        public float RailingBlockHeight => railingBlockHeight;
        public IReadOnlyList<FloorLayout> Floors => floors;
        public IReadOnlyList<Annex> Annexes => annexes;
        public float YardWallHeight => yardWallHeight;
        public float YardWallThickness => yardWallThickness;
        public float YardGateWidth => yardGateWidth;
        public float YardGateHeight => yardGateHeight;
        public float WatchtowerRoofHeight => watchtowerRoofHeight;
        public Color FloodlightColor => floodlightColor;
        public float FloodlightIntensity => floodlightIntensity;
        public float FloodlightRange => floodlightRange;
        public float FloodlightAngle => floodlightAngle;
        public float FloodlightHeight => floodlightHeight;
        public float ParapetHeight => parapetHeight;
        public float ParapetThickness => parapetThickness;
        public float HelipadSize => helipadSize;
        public Color LampColor => lampColor;
        public float LampIntensity => lampIntensity;
        public float LampRange => lampRange;
        public Color WallPaintColor => wallPaintColor;
        public Color BandPaintColor => bandPaintColor;
        public Color BandTrimColor => bandTrimColor;
        public float BandHeight => bandHeight;
        public Color ExteriorConcreteColor => exteriorConcreteColor;
        public Color FloorConcreteColor => floorConcreteColor;
        public float FloorJointSpacing => floorJointSpacing;
        public Color SteelColor => steelColor;
        public int CameraCellsPerCamera => cameraCellsPerCamera;
        public int CameraMaxPerRoom => cameraMaxPerRoom;
        public int DomeCellsPerCamera => domeCellsPerCamera;
        public int DomeMaxPerRoom => domeMaxPerRoom;
        public int MotionDetectorMinRoomCells => motionDetectorMinRoomCells;
        public int StrobesPerFloor => strobesPerFloor;
        public int SirensPerFloor => sirensPerFloor;
        public int WarningSignsPerFloor => warningSignsPerFloor;
        public IReadOnlyList<string> WarningTexts => warningTexts;
        public string GateFloorText => gateFloorText;
        public string CorridorFloorText => corridorFloorText;
        public string OutdoorWarningText => outdoorWarningText;
        public int OutdoorWarningSigns => outdoorWarningSigns;
        public float FurnishingDensity => furnishingDensity;
        public int BarricadesPerFloor => barricadesPerFloor;
        public int MedkitsOn(int floor) => CountOn(medkitsPerFloor, floor);
        public int PrimaryAmmoOn(int floor) => CountOn(primaryAmmoPerFloor, floor);
        public int PistolAmmoOn(int floor) => CountOn(pistolAmmoPerFloor, floor);

        private static int CountOn(int[] counts, int floor) => counts != null && floor >= 0 && floor < counts.Length ? Mathf.Max(0, counts[floor]) : 0;
        public Color SearchlightColor => searchlightColor;
        public float SearchlightIntensity => searchlightIntensity;
        public float SearchlightRange => searchlightRange;
        public int BeaconsPerFloor => beaconsPerFloor;
        public Color BeaconColor => beaconColor;
        public float BeaconIntensity => beaconIntensity;
        public float BeaconRange => beaconRange;

        /// <summary>Wall height between the top of one slab and the underside of the next.</summary>
        public float WallHeight => floorHeight - slabThickness;
        public float StepRise => floorHeight / stepsPerFloor;
        /// <summary>Horizontal length of one flight (half of the steps between two floors).</summary>
        public float FlightRun => stepsPerFloor / 2 * stepRun;
        /// <summary>Depth of the floor landing and the mid landing in the 2 x 2 cell stair core.</summary>
        public float StairLandingDepth => (2f * cellSize - wallThickness - FlightRun) * 0.5f;

        private void OnValidate()
        {
            if (stepsPerFloor % 2 != 0)
                stepsPerFloor++;

            float maxOpeningHeight = WallHeight - 0.1f;
            doorWidth = Mathf.Min(doorWidth, cellSize - 2f * doorFrameWidth - 2f * wallThickness);
            doorHeight = Mathf.Min(doorHeight, maxOpeningHeight - doorFrameWidth);
            windowWidth = Mathf.Min(windowWidth, cellSize - 2f * wallThickness);
            windowSillHeight = Mathf.Min(windowSillHeight, maxOpeningHeight - windowHeight);
            cellDoorWidth = Mathf.Min(cellDoorWidth, cellSize * 0.5f);
            stairGateWidth = Mathf.Min(stairGateWidth, cellSize - 2f * wallThickness);
            barThickness = Mathf.Min(barThickness, barSpacing * 0.5f);
            bandHeight = Mathf.Min(bandHeight, WallHeight - 0.5f);
        }
    }
}
