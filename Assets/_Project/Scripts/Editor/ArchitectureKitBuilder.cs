using System.Collections.Generic;
using BreakOut08.Core;
using BreakOut08.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Generates the modular architecture kit prefabs from BuildingConfig.
    /// The prefabs are generated output and are overwritten on every run: change BuildingConfig, not the prefabs.
    /// The config and the materials are only created when missing, so edits to them are kept.
    ///
    /// Conventions (y = 0 is the floor surface of the storey a piece belongs to):
    /// - Floor_Slab: pivot at the cell centre; the slab hangs below y = 0. It is also the ceiling of the storey below.
    /// - Wall pieces: pivot at the middle of a cell edge; the wall runs along local X; local +Z is the exterior side.
    /// - Wall_Corner: pivot at a grid vertex; placed wherever walls end.
    /// - Stair cores: 2 x 2 cells, pivot at the core's minimum (x, z) grid corner, entered from the local -Z edge.
    ///   Each core climbs from its own storey to the next. Use Stair_Core_Bottom on the lowest storey,
    ///   Stair_Core on the storeys in between, and Stair_Core_Top on the highest storey.
    /// </summary>
    public static class ArchitectureKitBuilder
    {
        public const string ConfigPath = "Assets/_Project/Config/BuildingConfig.asset";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Architecture";
        internal const string MaterialFolder = "Assets/_Project/Materials/Architecture";

        public const string FloorSlab = "Floor_Slab";
        public const string WallSolid = "Wall_Solid";
        public const string WallSolidExterior = "Wall_Solid_Exterior";
        public const string WallDoor = "Wall_Door";
        public const string WallDoorExterior = "Wall_Door_Exterior";
        public const string WallWindow = "Wall_Window";
        public const string WallCellBars = "Wall_CellBars";
        public const string WallCellBarsOpen = "Wall_CellBars_Open";
        public const string WallCorner = "Wall_Corner";
        public const string WallCornerExterior = "Wall_Corner_Exterior";
        public const string WallStairGate = "Wall_StairGate";
        public const string CeilingLamp = "Ceiling_Lamp";
        public const string StairCoreBottom = "Stair_Core_Bottom";
        public const string StairCore = "Stair_Core";
        public const string StairCoreTop = "Stair_Core_Top";
        public const string WallYard = "Wall_Yard";
        public const string WallYardDoor = "Wall_Yard_Door";
        public const string WallYardCorner = "Wall_Yard_Corner";
        public const string WallRailing = "Wall_Railing";
        public const string Watchtower = "Watchtower";
        public const string Floodlight = "Floodlight";
        public const string CoverBlock = "Cover_Block";
        public const string WallParapet = "Wall_Parapet";
        public const string WallParapetCorner = "Wall_Parapet_Corner";
        public const string Helipad = "Helipad";
        public const string SecurityCameraPiece = "Security_Camera";
        public const string EmergencyBeacon = "Emergency_Beacon";
        public const string FloorHazard = "Floor_Hazard";
        public const string FloorLine = "Floor_Line";
        public const string SecurityDome = "Security_Dome";
        public const string MotionDetector = "Motion_Detector";
        public const string WarningStrobe = "Warning_Strobe";
        public const string Siren = "Siren";
        public const string AlarmButton = "Alarm_Button";
        public const string FireAlarmPanel = "Fire_Alarm_Panel";
        public const string Intercom = "Intercom";
        public const string ExitSign = "Exit_Sign";
        public const string Searchlight = "Searchlight";
        public const string VehicleBarrier = "Vehicle_Barrier";

        // Material names (Materials/Architecture). Phase 11 > Apply Prison Look gives them textures and colours.
        internal const string FloorMaterial = "Concrete_Floor";
        internal const string WallMaterial = "Concrete_Wall";
        internal const string ExteriorMaterial = "Concrete_Exterior";
        internal const string MetalMaterial = "Metal_Dark";
        internal const string GlassMaterial = "Glass";
        internal const string LampMaterial = "Lamp_Emissive";
        internal const string DoorMaterial = "Door_Panel";
        internal const string LinePaintMaterial = "Paint_Yellow";
        internal const string HazardMaterial = "Hazard_Stripes";
        internal const string CameraBodyMaterial = "Camera_Body";
        internal const string CameraLensMaterial = "Camera_Lens";
        internal const string LedMaterial = "LED_Red";
        internal const string BeaconMaterial = "Beacon_Red";
        internal const string BeaconGlassMaterial = "Beacon_Glass";
        internal const string RedPaintMaterial = "Paint_Red";
        internal const string ExitGreenMaterial = "Exit_Green";
        internal const string ExitWhiteMaterial = "Exit_White";

        /// <summary>Height of the floor markings; lines along Z sit slightly higher than lines along X so crossings do not flicker.</summary>
        internal const float MarkingHeight = 0.004f;
        internal const float HazardHeight = 0.006f;

        private const float FrameProtrusion = 0.02f;
        private const float OverlapInset = 0.01f;
        private const float RailSize = 0.04f;
        private const float PostSize = 0.06f;
        private const float MaxRailingPostSpacing = 1.2f;
        private const float BarRailHeight = 0.06f;
        private const float BarMidRailY = 1f;
        private const float MaxComfortableStepRise = 0.3f;

        private enum StairVariant { Bottom, Middle, Top }

        private sealed class KitMaterials
        {
            public Material Floor;
            public Material Wall;
            public Material Metal;
            public Material Glass;
            public Material Lamp;
            public Material DoorPanel;
            /// <summary>Plain weathered concrete: the outside of the building, yard walls, roof parapets.</summary>
            public Material Exterior;
            public Material LinePaint;
            public Material Hazard;
            public Material CameraBody;
            public Material CameraLens;
            public Material Led;
            public Material Beacon;
            public Material BeaconGlass;
            public Material RedPaint;
            public Material ExitGreen;
            public Material ExitWhite;
        }

        [MenuItem("BreakOut08/Phase 2/Build Architecture Kit")]
        public static void BuildKit()
        {
            BuildingConfig config = GetOrCreateConfig();
            if (config.StairLandingDepth < 0.9f)
            {
                Debug.LogError($"[ArchitectureKit] Stair landings would be only {config.StairLandingDepth:0.00} m deep. " +
                               "Reduce Steps Per Floor or Step Run, or increase Cell Size, in BuildingConfig.");
                return;
            }
            if (config.StepRise > MaxComfortableStepRise)
                Debug.LogWarning($"[ArchitectureKit] Step rise is {config.StepRise:0.00} m; the player can only walk up {MaxComfortableStepRise} m steps.");

            KitMaterials materials = GetOrCreateMaterials();
            BlockoutGeometry.EnsureFolder(PrefabFolder);

            SavePiece(FloorSlab, root => BuildFloorSlab(root, config, materials));
            SavePiece(WallSolid, root => BuildWallSolid(root, config, materials, false));
            SavePiece(WallSolidExterior, root => BuildWallSolid(root, config, materials, true));
            SavePiece(WallDoor, root => BuildWallDoor(root, config, materials, false));
            SavePiece(WallDoorExterior, root => BuildWallDoor(root, config, materials, true));
            SavePiece(WallWindow, root => BuildWallWindow(root, config, materials));
            SavePiece(WallCellBars, root => BuildCellBars(root, config, materials, false));
            SavePiece(WallCellBarsOpen, root => BuildCellBars(root, config, materials, true));
            SavePiece(WallCorner, root => BuildWallCorner(root, config, materials, false));
            SavePiece(WallCornerExterior, root => BuildWallCorner(root, config, materials, true));
            SavePiece(WallStairGate, root => BuildStairGate(root, config, materials));
            SavePiece(CeilingLamp, root => BuildCeilingLamp(root, config, materials));
            SavePiece(StairCoreBottom, root => BuildStairCore(root, config, materials, StairVariant.Bottom, materials.Wall));
            SavePiece(StairCore, root => BuildStairCore(root, config, materials, StairVariant.Middle, materials.Wall));
            SavePiece(StairCoreTop, root => BuildStairCore(root, config, materials, StairVariant.Top, materials.Wall));
            SavePiece(WallYard, root => BuildWallYard(root, config, materials));
            SavePiece(WallYardDoor, root => BuildWallYardDoor(root, config, materials));
            SavePiece(WallYardCorner, root => BuildWallYardCorner(root, config, materials));
            SavePiece(WallRailing, root => BuildWallRailing(root, config, materials));
            SavePiece(Watchtower, root => BuildWatchtower(root, config, materials));
            SavePiece(Floodlight, root => BuildFloodlight(root, config, materials));
            SavePiece(CoverBlock, root => BuildCoverBlock(root, config, materials));
            SavePiece(WallParapet, root => BuildWallParapet(root, config, materials));
            SavePiece(WallParapetCorner, root => BuildWallParapetCorner(root, config, materials));
            SavePiece(Helipad, root => BuildHelipad(root, config, materials));
            SavePiece(SecurityCameraPiece, root => BuildSecurityCamera(root, config, materials));
            SavePiece(EmergencyBeacon, root => BuildEmergencyBeacon(root, config, materials));
            SavePiece(FloorHazard, root => BuildFloorHazard(root, config, materials));
            SavePiece(FloorLine, root => BuildFloorLine(root, config, materials));
            SavePiece(SecurityDome, root => BuildSecurityDome(root, config, materials));
            SavePiece(MotionDetector, root => BuildMotionDetector(root, config, materials));
            SavePiece(WarningStrobe, root => BuildWarningStrobe(root, config, materials));
            SavePiece(Siren, root => BuildSiren(root, config, materials));
            SavePiece(AlarmButton, root => BuildAlarmButton(root, materials));
            SavePiece(FireAlarmPanel, root => BuildFireAlarmPanel(root, materials));
            SavePiece(Intercom, root => BuildIntercom(root, materials));
            SavePiece(ExitSign, root => BuildExitSign(root, config, materials));
            SavePiece(Searchlight, root => BuildSearchlight(root, config, materials));
            SavePiece(VehicleBarrier, root => BuildVehicleBarrier(root, config, materials));

            AssetDatabase.SaveAssets();
            Debug.Log($"[ArchitectureKit] Built {AllPieces.Length} kit prefabs in {PrefabFolder}");
        }

        private static readonly string[] AllPieces =
        {
            FloorSlab, WallSolid, WallSolidExterior, WallDoor, WallDoorExterior, WallWindow, WallCellBars, WallCellBarsOpen,
            WallCorner, WallCornerExterior, WallStairGate, CeilingLamp,
            StairCoreBottom, StairCore, StairCoreTop,
            WallYard, WallYardDoor, WallYardCorner, WallRailing, Watchtower, Floodlight, CoverBlock,
            WallParapet, WallParapetCorner, Helipad,
            SecurityCameraPiece, EmergencyBeacon, FloorHazard, FloorLine,
            SecurityDome, MotionDetector, WarningStrobe, Siren, AlarmButton, FireAlarmPanel, Intercom, ExitSign, Searchlight, VehicleBarrier,
        };

        /// <summary>True when every kit prefab exists (false after a new piece is added until the kit is rebuilt).</summary>
        public static bool IsKitComplete()
        {
            foreach (string pieceName in AllPieces)
            {
                if (LoadPiece(pieceName) == null)
                    return false;
            }
            return true;
        }

        public static GameObject LoadPiece(string pieceName)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{pieceName}.prefab");
        }

        public static BuildingConfig GetOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildingConfig>(ConfigPath);
            if (config != null)
                return config;

            config = ScriptableObject.CreateInstance<BuildingConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ArchitectureKit] Created {ConfigPath}");
            return config;
        }

        /// <summary>Loads the kit materials, creating plain ones where missing (Apply Prison Look textures them).</summary>
        internal static void EnsureMaterials()
        {
            GetOrCreateMaterials();
        }

        private static KitMaterials GetOrCreateMaterials()
        {
            return new KitMaterials
            {
                Floor = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, FloorMaterial, new Color(0.33f, 0.33f, 0.35f), 0f, 0.15f),
                Wall = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, WallMaterial, new Color(0.52f, 0.5f, 0.47f), 0f, 0.1f),
                Exterior = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, ExteriorMaterial, new Color(0.6f, 0.59f, 0.56f), 0f, 0.08f),
                Metal = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, MetalMaterial, new Color(0.2f, 0.21f, 0.22f), 0.8f, 0.45f),
                Glass = BlockoutGeometry.GetOrCreateTransparentMaterial(MaterialFolder, GlassMaterial, new Color(0.65f, 0.75f, 0.8f, 0.18f), 0.9f),
                Lamp = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, LampMaterial, new Color(0.9f, 0.95f, 1f), new Color(2f, 2.3f, 2.7f)),
                DoorPanel = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, DoorMaterial, new Color(0.46f, 0.49f, 0.5f), 0.6f, 0.35f),
                LinePaint = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, LinePaintMaterial, new Color(0.8f, 0.62f, 0.08f), 0f, 0.3f),
                Hazard = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, HazardMaterial, Color.white, 0f, 0.3f),
                CameraBody = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, CameraBodyMaterial, new Color(0.78f, 0.78f, 0.75f), 0f, 0.5f),
                CameraLens = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, CameraLensMaterial, new Color(0.02f, 0.02f, 0.025f), 0f, 0.9f),
                Led = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, LedMaterial, new Color(0.4f, 0f, 0f), new Color(6f, 0.03f, 0.015f)),
                Beacon = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, BeaconMaterial, new Color(0.6f, 0.02f, 0.01f), new Color(10f, 0.1f, 0.05f)),
                BeaconGlass = BlockoutGeometry.GetOrCreateTransparentMaterial(MaterialFolder, BeaconGlassMaterial, new Color(0.85f, 0.05f, 0.03f, 0.45f), 0.85f),
                RedPaint = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, RedPaintMaterial, new Color(0.6f, 0.05f, 0.04f), 0f, 0.45f),
                ExitGreen = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, ExitGreenMaterial, new Color(0.05f, 0.5f, 0.15f), new Color(0.1f, 1.6f, 0.35f)),
                ExitWhite = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, ExitWhiteMaterial, new Color(0.9f, 0.95f, 0.9f), new Color(1.8f, 2f, 1.8f)),
            };
        }

        private static void SavePiece(string pieceName, System.Action<Transform> build)
        {
            var root = new GameObject(pieceName);
            try
            {
                build(root.transform);
                MeshMerger.MergePiece(root.transform, pieceName);
                BoxMeshLibrary.SaveIfDirty();
                MeshMerger.SaveIfDirty(MeshMerger.KitAssetPath);
                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{pieceName}.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void BuildFloorSlab(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            BlockoutGeometry.Box(root, "Slab", new Vector3(-half, -config.SlabThickness, -half), new Vector3(half, 0f, half), materials.Floor);
        }

        /// <summary>
        /// Interior walls show the painted two-tone wall material on both faces. Exterior walls (between the building and
        /// the outside) use plain exterior concrete on their +Z face, which the builder turns towards the outside.
        /// </summary>
        private static void BuildWallSolid(Transform root, BuildingConfig config, KitMaterials materials, bool exterior)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.WallThickness * 0.5f;
            BlockoutGeometry.Box(root, "Wall", new Vector3(-half, 0f, -halfThickness), new Vector3(half, config.WallHeight, halfThickness), materials.Wall, Outside(materials, exterior));
        }

        private static Material Outside(KitMaterials materials, bool exterior)
        {
            return exterior ? materials.Exterior : null;
        }

        /// <summary>
        /// Wall with a steel security door: a hinged leaf with a small barred vision window, kick plates, three hinges and
        /// a lever handle. The Door component opens it towards local +Z; the builder rotates each door piece so that side
        /// is the corridor or larger room. The exterior variant has plain exterior concrete on its +Z (outside) face.
        /// </summary>
        private static void BuildWallDoor(Transform root, BuildingConfig config, KitMaterials materials, bool exterior)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.WallThickness * 0.5f;
            float halfDoor = config.DoorWidth * 0.5f;
            float doorHeight = config.DoorHeight;
            float frame = config.DoorFrameWidth;
            float frameDepth = halfThickness + FrameProtrusion;
            Material outside = Outside(materials, exterior);

            BlockoutGeometry.Box(root, "Segment_Left", new Vector3(-half, 0f, -halfThickness), new Vector3(-halfDoor, doorHeight, halfThickness), materials.Wall, outside);
            BlockoutGeometry.Box(root, "Segment_Right", new Vector3(halfDoor, 0f, -halfThickness), new Vector3(half, doorHeight, halfThickness), materials.Wall, outside);
            BlockoutGeometry.Box(root, "Above_Door", new Vector3(-half, doorHeight, -halfThickness), new Vector3(half, config.WallHeight, halfThickness), materials.Wall, outside);

            // The frame is visual only and sits a centimetre inside the opening so its faces never overlap the wall's.
            Transform frameGroup = BlockoutGeometry.Group(root, "Frame");
            BlockoutGeometry.Box(frameGroup, "Jamb_Left", new Vector3(-halfDoor - frame, 0f, -frameDepth), new Vector3(-halfDoor + OverlapInset, doorHeight - OverlapInset, frameDepth), materials.Metal, false);
            BlockoutGeometry.Box(frameGroup, "Jamb_Right", new Vector3(halfDoor - OverlapInset, 0f, -frameDepth), new Vector3(halfDoor + frame, doorHeight - OverlapInset, frameDepth), materials.Metal, false);
            BlockoutGeometry.Box(frameGroup, "Head", new Vector3(-halfDoor - frame, doorHeight - OverlapInset, -frameDepth), new Vector3(halfDoor + frame, doorHeight + frame, frameDepth), materials.Metal, false);

            // The door leaf: the "Door" object is the hinge (on the left jamb) and rotates; it starts closed.
            // It moves, so nothing in it may be static (static batching would freeze it in place).
            const float leafThickness = 0.06f;
            const float gap = 0.02f;
            float leafWidth = config.DoorWidth - 2f * OverlapInset - 2f * gap;
            float leafHeight = doorHeight - OverlapInset - 2f * gap;
            float t = leafThickness * 0.5f;
            Transform hinge = BlockoutGeometry.Group(root, "Door");
            hinge.localPosition = new Vector3(-halfDoor + OverlapInset + gap, gap, 0f);

            // Steel plate around a small vision window at eye height.
            const float windowBottom = 1.45f;
            const float windowTop = 1.8f;
            const float windowHalfWidth = 0.15f;
            float windowMin = leafWidth * 0.5f - windowHalfWidth;
            float windowMax = leafWidth * 0.5f + windowHalfWidth;
            BlockoutGeometry.Box(hinge, "Leaf_Lower", new Vector3(0f, 0f, -t), new Vector3(leafWidth, windowBottom, t), materials.DoorPanel);
            BlockoutGeometry.Box(hinge, "Leaf_Upper", new Vector3(0f, windowTop, -t), new Vector3(leafWidth, leafHeight, t), materials.DoorPanel);
            BlockoutGeometry.Box(hinge, "Leaf_Left", new Vector3(0f, windowBottom, -t), new Vector3(windowMin, windowTop, t), materials.DoorPanel);
            BlockoutGeometry.Box(hinge, "Leaf_Right", new Vector3(windowMax, windowBottom, -t), new Vector3(leafWidth, windowTop, t), materials.DoorPanel);
            GameObject glass = BlockoutGeometry.Box(hinge, "Vision_Glass", new Vector3(windowMin, windowBottom, -0.004f), new Vector3(windowMax, windowTop, 0.004f), materials.Glass);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 1; i <= 3; i++)
            {
                float x = windowMin + (windowMax - windowMin) * i / 4f;
                BlockoutGeometry.Box(hinge, $"Vision_Bar_{i}", new Vector3(x - 0.01f, windowBottom, -0.014f), new Vector3(x + 0.01f, windowTop, 0.014f), materials.Metal, false);
            }

            BlockoutGeometry.Box(hinge, "Kick_Front", new Vector3(0.03f, 0.02f, t), new Vector3(leafWidth - 0.03f, 0.3f, t + 0.004f), materials.Metal, false);
            BlockoutGeometry.Box(hinge, "Kick_Back", new Vector3(0.03f, 0.02f, -t - 0.004f), new Vector3(leafWidth - 0.03f, 0.3f, -t), materials.Metal, false);
            foreach (float y in new[] { 0.25f, 1.05f, 1.85f })
                BlockoutGeometry.Box(hinge, "Hinge", new Vector3(-0.015f, y, -t - 0.012f), new Vector3(0.03f, y + 0.14f, t + 0.012f), materials.Metal, false);

            float handleX = leafWidth - 0.1f;
            const float handleY = 1.0f;
            BlockoutGeometry.Box(hinge, "Lock_Plate", new Vector3(handleX - 0.035f, handleY - 0.12f, -t - 0.01f), new Vector3(handleX + 0.025f, handleY + 0.13f, t + 0.01f), materials.Metal, false);
            BlockoutGeometry.Box(hinge, "Handle_Front", new Vector3(handleX - 0.14f, handleY, t + 0.03f), new Vector3(handleX, handleY + 0.035f, t + 0.05f), materials.Metal, false);
            BlockoutGeometry.Box(hinge, "Handle_Back", new Vector3(handleX - 0.14f, handleY, -t - 0.05f), new Vector3(handleX, handleY + 0.035f, -t - 0.03f), materials.Metal, false);
            foreach (Transform part in hinge.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;
            hinge.gameObject.AddComponent<Door>();
            // Doors open for guards, so the navigation mesh is baked as if they were not there (Phase 17).
            var modifier = hinge.gameObject.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
            modifier.ignoreFromBuild = true;
            modifier.applyToChildren = true;
        }

        private static void BuildWallWindow(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.WallThickness * 0.5f;
            float halfWindow = config.WindowWidth * 0.5f;
            float sill = config.WindowSillHeight;
            float top = sill + config.WindowHeight;

            // Windows are always in exterior walls: the +Z face is the outside.
            BlockoutGeometry.Box(root, "Segment_Left", new Vector3(-half, 0f, -halfThickness), new Vector3(-halfWindow, config.WallHeight, halfThickness), materials.Wall, materials.Exterior);
            BlockoutGeometry.Box(root, "Segment_Right", new Vector3(halfWindow, 0f, -halfThickness), new Vector3(half, config.WallHeight, halfThickness), materials.Wall, materials.Exterior);
            BlockoutGeometry.Box(root, "Below_Window", new Vector3(-halfWindow, 0f, -halfThickness), new Vector3(halfWindow, sill, halfThickness), materials.Wall, materials.Exterior);
            BlockoutGeometry.Box(root, "Above_Window", new Vector3(-halfWindow, top, -halfThickness), new Vector3(halfWindow, config.WallHeight, halfThickness), materials.Wall, materials.Exterior);

            // Glass on the exterior side blocks the player; bars on the interior side are visual only.
            GameObject glass = BlockoutGeometry.Box(root, "Glass", new Vector3(-halfWindow, sill, 0.02f), new Vector3(halfWindow, top, 0.04f), materials.Glass);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // Steel security grille on the interior side: a frame round the opening and a grid of bars (visual only;
            // the glass blocks the player). Merged into one mesh with the rest of the piece.
            Transform grille = BlockoutGeometry.Group(root, "Grille");
            float halfBar = config.BarThickness * 0.5f;
            const float grilleZ = -0.04f;
            const float frameWidth = 0.05f;
            BlockoutGeometry.Box(grille, "Frame_Bottom", new Vector3(-halfWindow, sill, grilleZ - 0.02f), new Vector3(halfWindow, sill + frameWidth, grilleZ + 0.02f), materials.Metal, false);
            BlockoutGeometry.Box(grille, "Frame_Top", new Vector3(-halfWindow, top - frameWidth, grilleZ - 0.02f), new Vector3(halfWindow, top, grilleZ + 0.02f), materials.Metal, false);
            BlockoutGeometry.Box(grille, "Frame_Left", new Vector3(-halfWindow, sill, grilleZ - 0.02f), new Vector3(-halfWindow + frameWidth, top, grilleZ + 0.02f), materials.Metal, false);
            BlockoutGeometry.Box(grille, "Frame_Right", new Vector3(halfWindow - frameWidth, sill, grilleZ - 0.02f), new Vector3(halfWindow, top, grilleZ + 0.02f), materials.Metal, false);
            int columns = Mathf.Max(2, Mathf.RoundToInt(config.WindowWidth / config.WindowGrilleSpacing));
            for (int i = 1; i < columns; i++)
            {
                float x = -halfWindow + config.WindowWidth * i / columns;
                BlockoutGeometry.Box(grille, $"Bar_{i}", new Vector3(x - halfBar, sill, grilleZ - halfBar), new Vector3(x + halfBar, top, grilleZ + halfBar), materials.Metal, false);
            }
            int rows = Mathf.Max(2, Mathf.RoundToInt(config.WindowHeight / config.WindowGrilleSpacing));
            for (int i = 1; i < rows; i++)
            {
                float y = sill + config.WindowHeight * i / rows;
                BlockoutGeometry.Box(grille, $"Rail_{i}", new Vector3(-halfWindow, y - 0.015f, grilleZ - 0.006f), new Vector3(halfWindow, y + 0.015f, grilleZ + 0.006f), materials.Metal, false);
            }
        }

        private static void BuildCellBars(Transform root, BuildingConfig config, KitMaterials materials, bool doorOpen)
        {
            BuildBarWall(root, config, materials, config.CellSize * 0.25f, config.CellDoorWidth, doorOpen);
        }

        /// <summary>
        /// Barred stair gate: a bar wall with an opening in the middle and a gate leaf hinged on its left post.
        /// The leaf ("Gate") is built closed (rotation 0) and carries a StairGate (Phase 16): locked until its floor's key
        /// is used, then it swings open towards local +Z. An invisible panel over the leaf lets the look-at ray hit the
        /// gate between its bars.
        /// </summary>
        private static void BuildStairGate(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float width = config.StairGateWidth;
            float doorMin = -width * 0.5f;
            BuildBarWall(root, config, materials, 0f, width, true);

            float halfBar = config.BarThickness * 0.5f;
            float halfStile = PostSize * 0.5f;
            float railDepth = halfStile + OverlapInset;
            float leafStart = halfStile + OverlapInset;
            float leafEnd = width - halfStile - OverlapInset;
            float leafTop = config.DoorHeight - 0.02f;
            const float leafBottom = 0.02f;

            Transform gate = BlockoutGeometry.Group(root, "Gate");
            gate.localPosition = new Vector3(doorMin, 0f, 0f);
            gate.localRotation = Quaternion.identity;

            BlockoutGeometry.Box(gate, "Stile_Hinge", new Vector3(leafStart, leafBottom, -halfStile), new Vector3(leafStart + PostSize, leafTop, halfStile), materials.Metal);
            BlockoutGeometry.Box(gate, "Stile_Latch", new Vector3(leafEnd - PostSize, leafBottom, -halfStile), new Vector3(leafEnd, leafTop, halfStile), materials.Metal);
            BlockoutGeometry.Box(gate, "Rail_Bottom", new Vector3(leafStart + PostSize, leafBottom, -railDepth), new Vector3(leafEnd - PostSize, leafBottom + BarRailHeight, railDepth), materials.Metal, false);
            BlockoutGeometry.Box(gate, "Rail_Middle", new Vector3(leafStart + PostSize, BarMidRailY, -railDepth), new Vector3(leafEnd - PostSize, BarMidRailY + BarRailHeight, railDepth), materials.Metal, false);
            BlockoutGeometry.Box(gate, "Rail_Top", new Vector3(leafStart + PostSize, leafTop - BarRailHeight, -railDepth), new Vector3(leafEnd - PostSize, leafTop, railDepth), materials.Metal, false);
            BlockoutGeometry.Box(gate, "Lock", new Vector3(leafEnd - PostSize - 0.04f, BarMidRailY - 0.08f, -0.06f), new Vector3(leafEnd, BarMidRailY + 0.1f, 0.06f), materials.Metal, false);

            float innerStart = leafStart + PostSize;
            float innerWidth = leafEnd - PostSize - innerStart;
            int leafBars = Mathf.Max(1, Mathf.FloorToInt(innerWidth / config.BarSpacing));
            for (int i = 1; i <= leafBars; i++)
            {
                float x = innerStart + innerWidth * i / (leafBars + 1);
                BlockoutGeometry.Box(gate, $"Bar_{i:00}", new Vector3(x - halfBar, leafBottom, -halfBar), new Vector3(x + halfBar, leafTop, halfBar), materials.Metal);
            }
            BlockoutGeometry.InvisibleBlocker(gate, "Leaf_Panel", new Vector3(leafStart, leafBottom, -halfStile), new Vector3(leafEnd, leafTop, halfStile));
            gate.gameObject.AddComponent<StairGate>();
            // The leaf swings, so it stays out of the merged static mesh.
            foreach (Transform part in gate.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;
        }

        /// <summary>A full-width wall of vertical bars with a door opening between two stiles.</summary>
        private static void BuildBarWall(Transform root, BuildingConfig config, KitMaterials materials, float doorCentre, float doorWidth, bool doorOpen)
        {
            float half = config.CellSize * 0.5f;
            float height = config.WallHeight;
            float doorHeight = config.DoorHeight;
            float doorMin = doorCentre - doorWidth * 0.5f;
            float doorMax = doorCentre + doorWidth * 0.5f;
            float halfBar = config.BarThickness * 0.5f;
            float halfStile = PostSize * 0.5f;
            float railDepth = halfStile + OverlapInset;
            const float railHeight = BarRailHeight;
            const float midRailY = BarMidRailY;

            // Vertical bars block the player; an open door leaves bars only above the door head.
            Transform bars = BlockoutGeometry.Group(root, "Bars");
            int barCount = Mathf.FloorToInt(config.CellSize / config.BarSpacing);
            float firstX = -half + (config.CellSize - (barCount - 1) * config.BarSpacing) * 0.5f;
            for (int i = 0; i < barCount; i++)
            {
                float x = firstX + i * config.BarSpacing;
                if (Mathf.Abs(x - doorMin) < halfStile + halfBar || Mathf.Abs(x - doorMax) < halfStile + halfBar)
                    continue;

                bool inDoorway = x > doorMin && x < doorMax;
                float bottom = doorOpen && inDoorway ? doorHeight + railHeight : 0f;
                BlockoutGeometry.Box(bars, $"Bar_{i:00}", new Vector3(x - halfBar, bottom, -halfBar), new Vector3(x + halfBar, height, halfBar), materials.Metal);
            }

            BlockoutGeometry.Box(root, "Door_Stile_Left", new Vector3(doorMin - halfStile, 0f, -halfStile), new Vector3(doorMin + halfStile, doorHeight, halfStile), materials.Metal);
            BlockoutGeometry.Box(root, "Door_Stile_Right", new Vector3(doorMax - halfStile, 0f, -halfStile), new Vector3(doorMax + halfStile, doorHeight, halfStile), materials.Metal);

            Transform rails = BlockoutGeometry.Group(root, "Rails");
            BlockoutGeometry.Box(rails, "Rail_Top", new Vector3(-half, height - railHeight, -railDepth), new Vector3(half, height, railDepth), materials.Metal, false);
            BlockoutGeometry.Box(rails, "Rail_DoorHead", new Vector3(-half, doorHeight, -railDepth), new Vector3(half, doorHeight + railHeight, railDepth), materials.Metal, false);
            if (doorOpen)
            {
                BlockoutGeometry.Box(rails, "Rail_Middle_Left", new Vector3(-half, midRailY, -railDepth), new Vector3(doorMin - halfStile, midRailY + railHeight, railDepth), materials.Metal, false);
                BlockoutGeometry.Box(rails, "Rail_Middle_Right", new Vector3(doorMax + halfStile, midRailY, -railDepth), new Vector3(half, midRailY + railHeight, railDepth), materials.Metal, false);
            }
            else
            {
                BlockoutGeometry.Box(rails, "Rail_Middle", new Vector3(-half, midRailY, -railDepth), new Vector3(half, midRailY + railHeight, railDepth), materials.Metal, false);
            }
        }

        /// <summary>
        /// Caged fluorescent fixture against the ceiling of its cell (a long tube inside a wire guard) with a point light
        /// below it. Pivot at the cell centre, floor level.
        /// </summary>
        private static void BuildCeilingLamp(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float ceiling = config.WallHeight;
            const float halfLength = 0.65f;
            const float halfWidth = 0.12f;
            const float wire = 0.008f;
            float cageBottom = ceiling - 0.22f;
            BlockoutGeometry.Box(root, "Housing", new Vector3(-halfLength, ceiling - 0.07f, -halfWidth), new Vector3(halfLength, ceiling, halfWidth), materials.Metal, false);
            GameObject tube = BlockoutGeometry.Box(root, "Tube", new Vector3(-halfLength + 0.05f, ceiling - 0.15f, -0.045f), new Vector3(halfLength - 0.05f, ceiling - 0.07f, 0.045f), materials.Lamp, false);
            tube.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform cage = BlockoutGeometry.Group(root, "Cage");
            foreach (float x in new[] { -halfLength, halfLength - 0.012f })
                BlockoutGeometry.Box(cage, "End", new Vector3(x, cageBottom, -halfWidth), new Vector3(x + 0.012f, ceiling - 0.07f, halfWidth), materials.Metal, false);
            foreach (float z in new[] { -halfWidth + 0.01f, halfWidth - 0.01f })
            {
                BlockoutGeometry.Box(cage, "Wire_Bottom", new Vector3(-halfLength, cageBottom, z - wire), new Vector3(halfLength, cageBottom + 2f * wire, z + wire), materials.Metal, false);
                BlockoutGeometry.Box(cage, "Wire_Side", new Vector3(-halfLength, ceiling - 0.14f, z - wire), new Vector3(halfLength, ceiling - 0.14f + 2f * wire, z + wire), materials.Metal, false);
            }
            foreach (float x in new[] { -0.4f, 0f, 0.4f })
                BlockoutGeometry.Box(cage, "Hoop", new Vector3(x - wire, cageBottom, -halfWidth + 0.01f), new Vector3(x + wire, cageBottom + 2f * wire, halfWidth - 0.01f), materials.Metal, false);

            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localPosition = new Vector3(0f, ceiling - 0.4f, 0f);
            var lamp = lightObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = config.LampColor;
            lamp.intensity = config.LampIntensity;
            lamp.range = config.LampRange;
            lamp.shadows = LightShadows.None;
        }

        // ---------------------------------------------------------------- Security and markings

        /// <summary>
        /// Security camera for a room corner. Pivot at the inner corner where two walls meet, floor level; it looks along
        /// local +Z (the builder turns it diagonally into the room). The head pans and its red LED blinks (SecurityCamera).
        /// </summary>
        private static void BuildSecurityCamera(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float mount = config.WallHeight - 0.35f;
            // The mount's back corners sink into the two walls.
            BlockoutGeometry.Box(root, "Mount", new Vector3(-0.07f, mount - 0.1f, -0.07f), new Vector3(0.07f, mount + 0.12f, 0.06f), materials.CameraBody, false);
            BlockoutGeometry.Box(root, "Arm", new Vector3(-0.02f, mount + 0.04f, 0f), new Vector3(0.02f, mount + 0.08f, 0.26f), materials.Metal, false);

            Transform head = BlockoutGeometry.Group(root, "Head");
            head.localPosition = new Vector3(0f, mount + 0.04f, 0.26f);
            Transform tilt = BlockoutGeometry.Group(head, "Tilt");
            tilt.localRotation = Quaternion.Euler(22f, 0f, 0f);
            BlockoutGeometry.Box(tilt, "Body", new Vector3(-0.065f, -0.12f, -0.06f), new Vector3(0.065f, 0f, 0.28f), materials.CameraBody, false);
            BlockoutGeometry.Box(tilt, "Hood", new Vector3(-0.08f, 0f, -0.06f), new Vector3(0.08f, 0.02f, 0.34f), materials.CameraBody, false);
            BlockoutGeometry.Box(tilt, "Lens", new Vector3(-0.045f, -0.105f, 0.28f), new Vector3(0.045f, -0.015f, 0.3f), materials.CameraLens, false);
            GameObject led = BlockoutGeometry.Box(tilt, "LED", new Vector3(0.048f, -0.032f, 0.28f), new Vector3(0.062f, -0.014f, 0.302f), materials.Led, false);
            led.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            foreach (Transform part in head.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;

            var securityCamera = root.gameObject.AddComponent<SecurityCamera>();
            var serialized = new SerializedObject(securityCamera);
            serialized.FindProperty("head").objectReferenceValue = head;
            serialized.FindProperty("led").objectReferenceValue = led.GetComponent<MeshRenderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Red emergency beacon on a wall bracket: a see-through red dome with a bright reflector turning inside it and
        /// two back-to-back red spot lights turning with it, so a beam always sweeps round the room. Pivot on the wall
        /// face at floor level, facing local +Z (into the room), like the wall clocks.
        /// </summary>
        private static void BuildEmergencyBeacon(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float y = config.WallHeight - 0.55f;
            const float centreZ = 0.32f;
            BlockoutGeometry.Box(root, "Back_Plate", new Vector3(-0.07f, y - 0.22f, 0f), new Vector3(0.07f, y - 0.04f, 0.02f), materials.Metal, false);
            BlockoutGeometry.Box(root, "Arm", new Vector3(-0.025f, y - 0.1f, 0f), new Vector3(0.025f, y - 0.06f, centreZ), materials.Metal, false);
            BlockoutGeometry.Box(root, "Base", new Vector3(-0.09f, y - 0.06f, centreZ - 0.09f), new Vector3(0.09f, y - 0.02f, centreZ + 0.09f), materials.Metal, false);
            GameObject dome = BlockoutGeometry.Box(root, "Dome", new Vector3(-0.08f, y - 0.02f, centreZ - 0.08f), new Vector3(0.08f, y + 0.15f, centreZ + 0.08f), materials.BeaconGlass, false);
            dome.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform rotor = BlockoutGeometry.Group(root, "Rotor");
            rotor.localPosition = new Vector3(0f, y + 0.06f, centreZ);
            var spinner = rotor.gameObject.AddComponent<Spinner>();
            var serialized = new SerializedObject(spinner);
            serialized.FindProperty("axis").vector3Value = Vector3.up;
            serialized.FindProperty("degreesPerSecond").floatValue = 300f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // Bright core and a reflector on each side, visible through the dome as it turns.
            BlockoutGeometry.Box(rotor, "Core", new Vector3(-0.02f, -0.06f, -0.02f), new Vector3(0.02f, 0.06f, 0.02f), materials.Beacon, false);
            BlockoutGeometry.Box(rotor, "Reflector_Front", new Vector3(-0.055f, -0.05f, 0.035f), new Vector3(0.055f, 0.05f, 0.05f), materials.Beacon, false);
            BlockoutGeometry.Box(rotor, "Reflector_Back", new Vector3(-0.055f, -0.05f, -0.05f), new Vector3(0.055f, 0.05f, -0.035f), materials.Beacon, false);
            foreach (Transform part in rotor.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.isStatic = false;
                if (part.TryGetComponent(out MeshRenderer partRenderer))
                    partRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var beams = new List<Light>();
            foreach (float yaw in new[] { 0f, 180f })
            {
                var lightObject = new GameObject(yaw == 0f ? "Light_Front" : "Light_Back");
                lightObject.transform.SetParent(rotor, false);
                // Aimed well down, so the beam lands on this room's floor rather than reaching through far walls.
                lightObject.transform.localRotation = Quaternion.Euler(32f, yaw, 0f);
                var spot = lightObject.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = config.BeaconColor;
                spot.intensity = config.BeaconIntensity;
                spot.range = config.BeaconRange;
                spot.spotAngle = 50f;
                spot.innerSpotAngle = 25f;
                spot.shadows = LightShadows.None;
                beams.Add(spot);
            }

            // The beams fade out while they point back at the wall, which they would otherwise shine through.
            var fader = root.gameObject.AddComponent<BeaconLights>();
            var faderSettings = new SerializedObject(fader);
            SerializedProperty list = faderSettings.FindProperty("beams");
            list.arraySize = beams.Count;
            for (int i = 0; i < beams.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = beams[i];
            faderSettings.FindProperty("intensity").floatValue = config.BeaconIntensity;
            faderSettings.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Yellow and black hazard stripes painted on the floor in front of a gate or doorway. Pivot at the middle of the
        /// cell edge (like the wall pieces); the strip lies on the local +Z side.
        /// </summary>
        private static void BuildFloorHazard(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f - 0.12f;
            BlockoutGeometry.Box(root, "Stripes", new Vector3(-half, 0f, 0.22f), new Vector3(half, HazardHeight, 0.82f), materials.Hazard, false);
        }

        /// <summary>A painted yellow walking line along a cell edge, on its local +Z side. Pivot as the wall pieces.</summary>
        private static void BuildFloorLine(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            BlockoutGeometry.Box(root, "Line", new Vector3(-half, 0f, 0.3f), new Vector3(half, MarkingHeight, 0.4f), materials.LinePaint, false);
        }

        // ---------------------------------------------------------------- Security equipment (Phase 11b)
        // Wall-mounted pieces: pivot on the wall face at floor level, facing local +Z (into the room), like the clocks.

        /// <summary>Ceiling-hung PTZ dome camera that slowly turns. Pivot at the cell centre, floor level.</summary>
        private static void BuildSecurityDome(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float ceiling = config.WallHeight;
            BlockoutGeometry.Box(root, "Pipe", new Vector3(-0.025f, ceiling - 0.3f, -0.025f), new Vector3(0.025f, ceiling, 0.025f), materials.Metal, false);
            BlockoutGeometry.Box(root, "Mount", new Vector3(-0.08f, ceiling - 0.34f, -0.08f), new Vector3(0.08f, ceiling - 0.3f, 0.08f), materials.CameraBody, false);

            Transform head = BlockoutGeometry.Group(root, "Head");
            head.localPosition = new Vector3(0f, ceiling - 0.34f, 0f);
            BlockoutGeometry.Box(head, "Housing", new Vector3(-0.13f, -0.08f, -0.13f), new Vector3(0.13f, 0f, 0.13f), materials.CameraBody, false);
            BlockoutGeometry.Box(head, "Dome", new Vector3(-0.1f, -0.17f, -0.1f), new Vector3(0.1f, -0.08f, 0.1f), materials.CameraLens, false);
            BlockoutGeometry.Box(head, "Dome_Tip", new Vector3(-0.06f, -0.21f, -0.06f), new Vector3(0.06f, -0.17f, 0.06f), materials.CameraLens, false);
            GameObject led = BlockoutGeometry.Box(head, "LED", new Vector3(-0.015f, -0.06f, 0.13f), new Vector3(0.015f, -0.03f, 0.14f), materials.Led, false);
            MakeMoving(head);
            AddSecurityCamera(root, head, led.GetComponent<MeshRenderer>(), 90f, 18f);
        }

        /// <summary>Small motion detector for a room corner (pivot and direction like Security_Camera) with a blinking LED.</summary>
        private static void BuildMotionDetector(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float y = config.WallHeight - 0.25f;
            BlockoutGeometry.Box(root, "Body", new Vector3(-0.06f, y - 0.09f, -0.05f), new Vector3(0.06f, y + 0.03f, 0.05f), materials.CameraBody, false);
            BlockoutGeometry.Box(root, "Lens", new Vector3(-0.04f, y - 0.07f, 0.05f), new Vector3(0.04f, y, 0.065f), materials.CameraLens, false);
            GameObject led = BlockoutGeometry.Box(root, "LED", new Vector3(0.02f, y + 0.005f, 0.05f), new Vector3(0.035f, y + 0.02f, 0.06f), materials.Led, false);
            led.isStatic = false;
            AddBlinker(root, led.GetComponent<MeshRenderer>(), 2.5f, 0.15f);
        }

        /// <summary>Red warning strobe: a lens with a flash inside that blinks quickly.</summary>
        private static void BuildWarningStrobe(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float y = config.WallHeight - 0.8f;
            BlockoutGeometry.Box(root, "Base", new Vector3(-0.07f, y - 0.05f, 0f), new Vector3(0.07f, y + 0.05f, 0.06f), materials.Metal, false);
            GameObject lens = BlockoutGeometry.Box(root, "Lens", new Vector3(-0.05f, y - 0.04f, 0.06f), new Vector3(0.05f, y + 0.07f, 0.16f), materials.BeaconGlass, false);
            lens.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            GameObject flash = BlockoutGeometry.Box(root, "Flash", new Vector3(-0.035f, y - 0.025f, 0.075f), new Vector3(0.035f, y + 0.055f, 0.145f), materials.Beacon, false);
            flash.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            flash.isStatic = false;
            AddBlinker(root, flash.GetComponent<MeshRenderer>(), 0.9f, 0.12f);
        }

        /// <summary>Industrial siren: red motor housing with a steel horn grille.</summary>
        private static void BuildSiren(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float y = config.WallHeight - 0.65f;
            BlockoutGeometry.Box(root, "Bracket", new Vector3(-0.05f, y - 0.14f, 0f), new Vector3(0.05f, y + 0.14f, 0.04f), materials.Metal, false);
            BlockoutGeometry.Box(root, "Motor", new Vector3(-0.1f, y - 0.1f, 0.04f), new Vector3(0.1f, y + 0.1f, 0.2f), materials.RedPaint, false);
            BlockoutGeometry.Box(root, "Horn", new Vector3(-0.13f, y - 0.13f, 0.2f), new Vector3(0.13f, y + 0.13f, 0.25f), materials.Metal, false);
            for (int i = -2; i <= 2; i++)
                BlockoutGeometry.Box(root, "Grille_Slat", new Vector3(-0.11f, y + i * 0.045f - 0.01f, 0.25f), new Vector3(0.11f, y + i * 0.045f + 0.01f, 0.265f), materials.CameraLens, false);
            BlockoutGeometry.Box(root, "Cap", new Vector3(-0.05f, y - 0.05f, 0.265f), new Vector3(0.05f, y + 0.05f, 0.29f), materials.Metal, false);
        }

        /// <summary>Emergency alarm button in a yellow housing at hand height.</summary>
        private static void BuildAlarmButton(Transform root, KitMaterials materials)
        {
            const float y = 1.4f;
            BlockoutGeometry.Box(root, "Housing", new Vector3(-0.08f, y - 0.08f, 0f), new Vector3(0.08f, y + 0.08f, 0.05f), materials.LinePaint, false);
            BlockoutGeometry.Box(root, "Button", new Vector3(-0.04f, y - 0.04f, 0.05f), new Vector3(0.04f, y + 0.04f, 0.08f), materials.RedPaint, false);
            BlockoutGeometry.Box(root, "Guard", new Vector3(-0.07f, y + 0.05f, 0.05f), new Vector3(0.07f, y + 0.065f, 0.1f), materials.Metal, false);
        }

        /// <summary>Red fire alarm panel with a dark display and a bell.</summary>
        private static void BuildFireAlarmPanel(Transform root, KitMaterials materials)
        {
            const float y = 1.5f;
            BlockoutGeometry.Box(root, "Panel", new Vector3(-0.17f, y - 0.22f, 0f), new Vector3(0.17f, y + 0.22f, 0.08f), materials.RedPaint, false);
            BlockoutGeometry.Box(root, "Display", new Vector3(-0.12f, y + 0.06f, 0.08f), new Vector3(0.12f, y + 0.16f, 0.086f), materials.CameraLens, false);
            BlockoutGeometry.Box(root, "Bell", new Vector3(-0.06f, y - 0.18f, 0.08f), new Vector3(0.06f, y - 0.06f, 0.12f), materials.Metal, false);
            GameObject led = BlockoutGeometry.Box(root, "Status_LED", new Vector3(0.1f, y - 0.02f, 0.08f), new Vector3(0.13f, y + 0.01f, 0.09f), materials.ExitGreen, false);
            led.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Steel wall intercom with a speaker grille and a call button.</summary>
        private static void BuildIntercom(Transform root, KitMaterials materials)
        {
            const float y = 1.45f;
            BlockoutGeometry.Box(root, "Plate", new Vector3(-0.08f, y - 0.14f, 0f), new Vector3(0.08f, y + 0.14f, 0.025f), materials.Metal, false);
            for (int i = 0; i < 4; i++)
                BlockoutGeometry.Box(root, "Speaker_Slot", new Vector3(-0.05f, y + 0.02f + i * 0.022f, 0.025f), new Vector3(0.05f, y + 0.032f + i * 0.022f, 0.03f), materials.CameraLens, false);
            BlockoutGeometry.Box(root, "Button", new Vector3(-0.025f, y - 0.09f, 0.025f), new Vector3(0.025f, y - 0.04f, 0.045f), materials.LinePaint, false);
        }

        /// <summary>Glowing green EXIT sign above a doorway, with the letters built from bars.</summary>
        private static void BuildExitSign(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float y = config.DoorHeight + 0.33f;
            BlockoutGeometry.Box(root, "Housing", new Vector3(-0.22f, y - 0.1f, 0f), new Vector3(0.22f, y + 0.1f, 0.05f), materials.Metal, false);
            GameObject face = BlockoutGeometry.Box(root, "Face", new Vector3(-0.2f, y - 0.085f, 0.05f), new Vector3(0.2f, y + 0.085f, 0.055f), materials.ExitGreen, false);
            face.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform letters = BlockoutGeometry.Group(root, "Letters");
            letters.localPosition = new Vector3(0f, y, 0.055f);
            const float h = 0.1f;
            const float w = 0.06f;
            const float s = 0.016f;
            const float depth = 0.003f;
            float x0 = -(4f * w + 3f * 0.025f) * 0.5f;
            void Bar(string barName, float xMin, float yMin, float xMax, float yMax) =>
                BlockoutGeometry.Box(letters, barName, new Vector3(xMin, yMin, 0f), new Vector3(xMax, yMax, depth), materials.ExitWhite, false);

            // E
            Bar("E_Stem", x0, -h * 0.5f, x0 + s, h * 0.5f);
            Bar("E_Top", x0, h * 0.5f - s, x0 + w, h * 0.5f);
            Bar("E_Middle", x0, -s * 0.5f, x0 + w * 0.85f, s * 0.5f);
            Bar("E_Bottom", x0, -h * 0.5f, x0 + w, -h * 0.5f + s);
            // X: two diagonal bars
            float xCentre = x0 + (w + 0.025f) + w * 0.5f;
            float diagonal = Mathf.Sqrt(w * w + h * h);
            float angle = Mathf.Atan2(w, h) * Mathf.Rad2Deg;
            foreach (float sign in new[] { 1f, -1f })
            {
                Transform stroke = BlockoutGeometry.Group(letters, "X_Stroke");
                stroke.localPosition = new Vector3(xCentre, 0f, 0f);
                stroke.localRotation = Quaternion.Euler(0f, 0f, sign * angle);
                BlockoutGeometry.Box(stroke, "Bar", new Vector3(-s * 0.5f, -diagonal * 0.5f, 0f), new Vector3(s * 0.5f, diagonal * 0.5f, depth), materials.ExitWhite, false);
            }
            // I
            float iCentre = x0 + 2f * (w + 0.025f) + w * 0.5f;
            Bar("I", iCentre - s * 0.5f, -h * 0.5f, iCentre + s * 0.5f, h * 0.5f);
            // T
            float tStart = x0 + 3f * (w + 0.025f);
            Bar("T_Top", tStart, h * 0.5f - s, tStart + w, h * 0.5f);
            Bar("T_Stem", tStart + (w - s) * 0.5f, -h * 0.5f, tStart + (w + s) * 0.5f, h * 0.5f - s);
            foreach (MeshRenderer letter in letters.GetComponentsInChildren<MeshRenderer>(true))
                letter.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Searchlight on a pedestal that sweeps left and right. Pivot at its foot, aimed along local +Z.</summary>
        private static void BuildSearchlight(Transform root, BuildingConfig config, KitMaterials materials)
        {
            BlockoutGeometry.Box(root, "Pedestal", new Vector3(-0.08f, 0f, -0.08f), new Vector3(0.08f, 1.05f, 0.08f), materials.Metal, false);
            Transform head = BlockoutGeometry.Group(root, "Head");
            head.localPosition = new Vector3(0f, 1.15f, 0f);
            BlockoutGeometry.Box(head, "Yoke", new Vector3(-0.25f, -0.1f, -0.05f), new Vector3(0.25f, -0.06f, 0.05f), materials.Metal, false);
            Transform lamp = BlockoutGeometry.Group(head, "Lamp");
            lamp.localPosition = new Vector3(0f, 0.12f, 0f);
            lamp.localRotation = Quaternion.Euler(12f, 0f, 0f);
            BlockoutGeometry.Box(lamp, "Housing", new Vector3(-0.2f, -0.2f, -0.3f), new Vector3(0.2f, 0.2f, 0.25f), materials.Metal, false);
            GameObject lens = BlockoutGeometry.Box(lamp, "Lens", new Vector3(-0.17f, -0.17f, 0.25f), new Vector3(0.17f, 0.17f, 0.27f), materials.Lamp, false);
            lens.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(lamp, false);
            lightObject.transform.localPosition = new Vector3(0f, 0f, 0.3f);
            var spot = lightObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = config.SearchlightColor;
            spot.intensity = config.SearchlightIntensity;
            spot.range = config.SearchlightRange;
            spot.spotAngle = 16f;
            spot.innerSpotAngle = 8f;
            spot.shadows = LightShadows.None;
            MakeMoving(head);
            AddSecurityCamera(root, head, null, 70f, 14f);
        }

        /// <summary>
        /// Vehicle barrier beside a yard gateway, its striped boom raised so the way stays open. Pivot at the middle of
        /// the gateway edge (like the wall pieces); it stands on the local +Z side.
        /// </summary>
        private static void BuildVehicleBarrier(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float x = config.YardGateWidth * 0.5f + 0.35f;
            float z = config.YardWallThickness * 0.5f + 0.5f;
            BlockoutGeometry.Box(root, "Post", new Vector3(x - 0.15f, 0f, z - 0.15f), new Vector3(x + 0.15f, 1.05f, z + 0.15f), materials.LinePaint);
            BlockoutGeometry.Box(root, "Boom", new Vector3(x - 0.05f, 0.9f, z - 0.05f), new Vector3(x + 0.05f, 4.1f, z + 0.05f), materials.Hazard, false);
            BlockoutGeometry.Box(root, "Counterweight", new Vector3(x - 0.09f, 0.55f, z - 0.09f), new Vector3(x + 0.09f, 0.9f, z + 0.09f), materials.Metal, false);
        }

        /// <summary>Coiled razor wire along local X at height y: rings of short segments, slightly tilted, merged with the piece.</summary>
        private static void RazorWire(Transform root, float fromX, float toX, float y, float radius, KitMaterials materials)
        {
            Transform coil = BlockoutGeometry.Group(root, "RazorWire");
            const float loopSpacing = 0.25f;
            const int segments = 8;
            const float thickness = 0.012f;
            float segmentLength = 2f * Mathf.PI * radius / segments * 1.05f;
            int loops = Mathf.Max(1, Mathf.RoundToInt((toX - fromX) / loopSpacing));
            for (int l = 0; l < loops; l++)
            {
                Transform loop = BlockoutGeometry.Group(coil, "Loop");
                loop.localPosition = new Vector3(fromX + (l + 0.5f) * (toX - fromX) / loops, y, 0f);
                loop.localRotation = Quaternion.Euler(0f, 18f, 0f);
                for (int i = 0; i < segments; i++)
                {
                    Transform segment = BlockoutGeometry.Group(loop, "Segment");
                    segment.localRotation = Quaternion.Euler(i * 360f / segments, 0f, 0f);
                    BlockoutGeometry.Box(segment, "Wire", new Vector3(-thickness * 0.5f, radius - thickness * 0.5f, -segmentLength * 0.5f),
                        new Vector3(thickness * 0.5f, radius + thickness * 0.5f, segmentLength * 0.5f), materials.Metal, false);
                }
            }
        }

        /// <summary>Marks a moving part (and everything in it) non-static, so it is not merged or batched.</summary>
        private static void MakeMoving(Transform part)
        {
            foreach (Transform child in part.GetComponentsInChildren<Transform>(true))
                child.gameObject.isStatic = false;
        }

        private static void AddSecurityCamera(Transform root, Transform head, MeshRenderer led, float panAngle, float panPeriod)
        {
            var securityCamera = root.gameObject.AddComponent<SecurityCamera>();
            var serialized = new SerializedObject(securityCamera);
            serialized.FindProperty("head").objectReferenceValue = head;
            serialized.FindProperty("led").objectReferenceValue = led;
            serialized.FindProperty("panAngle").floatValue = panAngle;
            serialized.FindProperty("panPeriod").floatValue = panPeriod;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddBlinker(Transform root, MeshRenderer lit, float period, float litFraction)
        {
            var blinker = root.gameObject.AddComponent<Blinker>();
            var serialized = new SerializedObject(blinker);
            SerializedProperty list = serialized.FindProperty("lit");
            list.arraySize = 1;
            list.GetArrayElementAtIndex(0).objectReferenceValue = lit;
            serialized.FindProperty("period").floatValue = period;
            serialized.FindProperty("litFraction").floatValue = litFraction;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Yard pieces (outdoor layouts)

        /// <summary>Tall concrete yard wall with three strands of barbed wire along the top. Same conventions as Wall_Solid.</summary>
        private static void BuildWallYard(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.YardWallThickness * 0.5f;
            BlockoutGeometry.Box(root, "Wall", new Vector3(-half, 0f, -halfThickness), new Vector3(half, config.YardWallHeight, halfThickness), materials.Exterior);
            BarbedWire(root, -half, half, config, materials);
            RazorWire(root, -half, half, config.YardWallHeight + 0.62f, 0.17f, materials);
        }

        /// <summary>Yard wall with a wide gateway in the middle.</summary>
        private static void BuildWallYardDoor(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.YardWallThickness * 0.5f;
            float halfGate = config.YardGateWidth * 0.5f;
            float height = config.YardWallHeight;
            BlockoutGeometry.Box(root, "Segment_Left", new Vector3(-half, 0f, -halfThickness), new Vector3(-halfGate, height, halfThickness), materials.Exterior);
            BlockoutGeometry.Box(root, "Segment_Right", new Vector3(halfGate, 0f, -halfThickness), new Vector3(half, height, halfThickness), materials.Exterior);
            BlockoutGeometry.Box(root, "Above_Gate", new Vector3(-halfGate, config.YardGateHeight, -halfThickness), new Vector3(halfGate, height, halfThickness), materials.Exterior);
            BarbedWire(root, -half, half, config, materials);
            RazorWire(root, -half, half, config.YardWallHeight + 0.62f, 0.17f, materials);
        }

        private static void BuildWallYardCorner(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float halfPost = config.YardWallThickness * 0.5f + OverlapInset;
            BlockoutGeometry.Box(root, "Post", new Vector3(-halfPost, 0f, -halfPost), new Vector3(halfPost, config.YardWallHeight + 0.5f, halfPost), materials.Exterior);
        }

        private static void BarbedWire(Transform root, float fromX, float toX, BuildingConfig config, KitMaterials materials)
        {
            Transform wire = BlockoutGeometry.Group(root, "BarbedWire");
            float top = config.YardWallHeight;
            const float strand = 0.025f;
            for (int i = 1; i <= 3; i++)
            {
                float y = top + 0.13f * i;
                BlockoutGeometry.Box(wire, $"Strand_{i}", new Vector3(fromX, y - strand, -strand), new Vector3(toX, y + strand, strand), materials.Metal, false);
            }
            foreach (float x in new[] { fromX + 0.3f, 0f, toX - 0.3f })
                BlockoutGeometry.Box(wire, "Post", new Vector3(x - 0.03f, top, -0.03f), new Vector3(x + 0.03f, top + 0.45f, 0.03f), materials.Metal, false);
        }

        /// <summary>A railing along a cell edge (local X), with the invisible blocker above it. Used for bridges and drops.</summary>
        private static void BuildWallRailing(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            Railing(root, "Railing", new Vector3(-half, 0f, 0f), new Vector3(half, 0f, 0f), config, materials.Metal);
        }

        /// <summary>
        /// Watchtower on a 2 x 2 cell block, same pivot and orientation as the stair cores (entered from local -Z).
        /// A full flight of stairs rises one floor height to a railed lookout under a roof. The layout's yard walls
        /// around the block enclose the base and form a low parapet around the lookout.
        /// </summary>
        private static void BuildWatchtower(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float size = 2f * config.CellSize;
            float lookout = config.FloorHeight;
            float roof = lookout + config.WatchtowerRoofHeight;

            BuildStairCore(BlockoutGeometry.Group(root, "Stairs"), config, materials, StairVariant.Bottom, materials.Exterior);
            Transform top = BlockoutGeometry.Group(root, "Lookout");
            top.localPosition = new Vector3(0f, lookout, 0f);
            BuildStairCore(top, config, materials, StairVariant.Top, materials.Exterior);

            // Invisible blockers around the lookout edge so the player cannot jump off over the low parapet.
            float edge = config.YardWallThickness * 0.5f;
            float blockTop = lookout + config.RailingBlockHeight;
            BlockoutGeometry.InvisibleBlocker(root, "Blocker_South", new Vector3(0f, lookout, 0f), new Vector3(size, blockTop, edge));
            BlockoutGeometry.InvisibleBlocker(root, "Blocker_North", new Vector3(0f, lookout, size - edge), new Vector3(size, blockTop, size));
            BlockoutGeometry.InvisibleBlocker(root, "Blocker_West", new Vector3(0f, lookout, 0f), new Vector3(edge, blockTop, size));
            BlockoutGeometry.InvisibleBlocker(root, "Blocker_East", new Vector3(size - edge, lookout, 0f), new Vector3(size, blockTop, size));

            Transform roofGroup = BlockoutGeometry.Group(root, "Roof");
            const float post = 0.15f;
            foreach (Vector2 corner in new[] { new Vector2(edge, edge), new Vector2(size - edge - post, edge), new Vector2(edge, size - edge - post), new Vector2(size - edge - post, size - edge - post) })
                BlockoutGeometry.Box(roofGroup, "Post", new Vector3(corner.x, config.YardWallHeight, corner.y), new Vector3(corner.x + post, roof, corner.y + post), materials.Metal);
            BlockoutGeometry.Box(roofGroup, "Roof", new Vector3(-0.3f, roof, -0.3f), new Vector3(size + 0.3f, roof + 0.2f, size + 0.3f), materials.Metal);

            // Sweeping searchlight in the back corner of the lookout.
            Transform searchlight = BlockoutGeometry.Group(root, "Searchlight");
            searchlight.localPosition = new Vector3(size - edge - 0.5f, lookout, size - edge - 0.5f);
            BuildSearchlight(searchlight, config, materials);
        }

        /// <summary>Pole with a downward floodlight. Pivot at the cell centre, ground level.</summary>
        private static void BuildFloodlight(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float height = config.FloodlightHeight;
            BlockoutGeometry.Box(root, "Pole", new Vector3(-0.08f, 0f, -0.08f), new Vector3(0.08f, height, 0.08f), materials.Metal);
            BlockoutGeometry.Box(root, "Head", new Vector3(-0.35f, height, -0.25f), new Vector3(0.35f, height + 0.2f, 0.25f), materials.Metal, false);
            GameObject panel = BlockoutGeometry.Box(root, "Panel", new Vector3(-0.3f, height - 0.01f, -0.2f), new Vector3(0.3f, height, 0.2f), materials.Lamp, false);
            panel.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var lightObject = new GameObject("Light");
            lightObject.transform.SetParent(root, false);
            lightObject.transform.localPosition = new Vector3(0f, height - 0.1f, 0f);
            lightObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var spot = lightObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = config.FloodlightColor;
            spot.intensity = config.FloodlightIntensity;
            spot.range = config.FloodlightRange;
            spot.spotAngle = config.FloodlightAngle;
            spot.shadows = LightShadows.None;
        }

        /// <summary>Low concrete block for cover, centred in its cell.</summary>
        private static void BuildCoverBlock(Transform root, BuildingConfig config, KitMaterials materials)
        {
            BlockoutGeometry.Box(root, "Block", new Vector3(-1.2f, 0f, -0.5f), new Vector3(1.2f, 1.2f, 0.5f), materials.Exterior);
        }

        // ---------------------------------------------------------------- Roof pieces

        /// <summary>Low roof-edge wall with an invisible blocker above it, so the player cannot jump off the roof.</summary>
        private static void BuildWallParapet(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.ParapetThickness * 0.5f;
            BlockoutGeometry.Box(root, "Parapet", new Vector3(-half, 0f, -halfThickness), new Vector3(half, config.ParapetHeight, halfThickness), materials.Exterior);
            RazorWire(root, -half, half, config.ParapetHeight + 0.17f, 0.16f, materials);
            BlockoutGeometry.InvisibleBlocker(root, "Blocker", new Vector3(-half, config.ParapetHeight, -halfThickness), new Vector3(half, config.RailingBlockHeight, halfThickness));
        }

        private static void BuildWallParapetCorner(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float halfPost = config.ParapetThickness * 0.5f + OverlapInset;
            BlockoutGeometry.Box(root, "Post", new Vector3(-halfPost, 0f, -halfPost), new Vector3(halfPost, config.ParapetHeight + OverlapInset, halfPost), materials.Exterior);
            BlockoutGeometry.InvisibleBlocker(root, "Blocker", new Vector3(-halfPost, config.ParapetHeight, -halfPost), new Vector3(halfPost, config.RailingBlockHeight, halfPost));
        }

        /// <summary>Square landing pad with an H marking and edge lights, centred on its cell. Pivot at the floor surface.</summary>
        private static void BuildHelipad(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.HelipadSize * 0.5f;
            const float padHeight = 0.06f;
            const float markHeight = padHeight + 0.01f;
            BlockoutGeometry.Box(root, "Pad", new Vector3(-half, 0f, -half), new Vector3(half, padHeight, half), materials.Metal);

            Transform marking = BlockoutGeometry.Group(root, "Marking");
            float markHalf = half * 0.45f;
            BlockoutGeometry.Box(marking, "H_Left", new Vector3(-markHalf, padHeight, -markHalf), new Vector3(-markHalf + 0.6f, markHeight, markHalf), materials.Lamp, false);
            BlockoutGeometry.Box(marking, "H_Right", new Vector3(markHalf - 0.6f, padHeight, -markHalf), new Vector3(markHalf, markHeight, markHalf), materials.Lamp, false);
            BlockoutGeometry.Box(marking, "H_Bar", new Vector3(-markHalf + 0.6f, padHeight, -0.3f), new Vector3(markHalf - 0.6f, markHeight, 0.3f), materials.Lamp, false);

            Transform lights = BlockoutGeometry.Group(root, "EdgeLights");
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                var point = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (half - 0.3f);
                GameObject edgeLight = BlockoutGeometry.Box(lights, $"Light_{i:00}", point + new Vector3(-0.12f, padHeight, -0.12f), point + new Vector3(0.12f, padHeight + 0.12f, 0.12f), materials.Lamp, false);
                edgeLight.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        /// <summary>Wall end post. The exterior variant (plain concrete) is used where a post touches the outside.</summary>
        private static void BuildWallCorner(Transform root, BuildingConfig config, KitMaterials materials, bool exterior)
        {
            // Slightly thicker than the walls so the post's faces never overlap a wall face.
            float halfPost = config.WallThickness * 0.5f + OverlapInset;
            BlockoutGeometry.Box(root, "Post", new Vector3(-halfPost, 0f, -halfPost), new Vector3(halfPost, config.WallHeight, halfPost), exterior ? materials.Exterior : materials.Wall);
        }

        private static void BuildStairCore(Transform root, BuildingConfig config, KitMaterials materials, StairVariant variant, Material wall)
        {
            float cell = config.CellSize;
            float size = 2f * cell;
            float halfThickness = config.WallThickness * 0.5f;
            float slab = config.SlabThickness;
            float landingEnd = halfThickness + config.StairLandingDepth;
            float flightEnd = landingEnd + config.FlightRun;
            float midHeight = config.FloorHeight * 0.5f;
            float centreWallMin = cell - halfThickness;
            float centreWallMax = cell + halfThickness;

            if (variant == StairVariant.Bottom)
                BlockoutGeometry.Box(root, "Floor", new Vector3(0f, -slab, 0f), new Vector3(size, 0f, size), materials.Floor);
            else
                BlockoutGeometry.Box(root, "Floor_Landing", new Vector3(0f, -slab, 0f), new Vector3(size, 0f, landingEnd), materials.Floor);

            if (variant == StairVariant.Top)
            {
                // No stairs up. Only the floor landing is covered: a slab over the flights or the mid landing below
                // would leave less headroom than a standing player needs. The open stairwell is railed off, except
                // where the flight from below arrives (right half of the landing edge).
                float landingRailZ = landingEnd - PostSize;
                Railing(root, "Railing_Landing", new Vector3(halfThickness + PostSize, 0f, landingRailZ), new Vector3(cell - 0.15f, 0f, landingRailZ), config, materials.Metal);
                Railing(root, "Railing_Side", new Vector3(cell, 0f, landingEnd), new Vector3(cell, 0f, flightEnd), config, materials.Metal);
                return;
            }

            int stepsPerFlight = config.StepsPerFloor / 2;
            float rise = config.StepRise;
            float run = config.StepRun;
            float underside = config.StairThickness;

            // First flight climbs along +Z on the left half, from the floor landing to the mid landing.
            Transform flightOne = BlockoutGeometry.Group(root, "Flight_1");
            for (int i = 0; i < stepsPerFlight; i++)
            {
                float z = landingEnd + run * i;
                float top = rise * (i + 1);
                BlockoutGeometry.Box(flightOne, $"Step_{i + 1:00}", new Vector3(halfThickness, top - rise - underside, z), new Vector3(centreWallMin, top, z + run), materials.Floor);
            }

            BlockoutGeometry.Box(root, "Mid_Landing", new Vector3(0f, midHeight - slab, flightEnd), new Vector3(size, midHeight, size), materials.Floor);

            // Second flight climbs back along -Z on the right half, arriving on the next storey's floor landing.
            Transform flightTwo = BlockoutGeometry.Group(root, "Flight_2");
            for (int i = 0; i < stepsPerFlight; i++)
            {
                float z = flightEnd - run * i;
                float top = midHeight + rise * (i + 1);
                BlockoutGeometry.Box(flightTwo, $"Step_{i + 1:00}", new Vector3(centreWallMax, top - rise - underside, z - run), new Vector3(size - halfThickness, top, z), materials.Floor);
            }

            BlockoutGeometry.Box(root, "Centre_Wall", new Vector3(centreWallMin, 0f, landingEnd), new Vector3(centreWallMax, config.FloorHeight, flightEnd), wall);
        }

        /// <summary>Builds an axis-aligned railing between two points on the floor, with an invisible blocker above it.</summary>
        private static void Railing(Transform parent, string railingName, Vector3 from, Vector3 to, BuildingConfig config, Material material)
        {
            Transform railing = BlockoutGeometry.Group(parent, railingName);
            float height = config.RailingHeight;
            float halfPost = PostSize * 0.5f;
            float halfRail = RailSize * 0.5f;

            int segments = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to) / MaxRailingPostSpacing));
            for (int i = 0; i <= segments; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / segments);
                BlockoutGeometry.Box(railing, $"Post_{i}", point + new Vector3(-halfPost, 0f, -halfPost), point + new Vector3(halfPost, height + OverlapInset, halfPost), material, false);
            }

            Vector3 railExtent = new Vector3(halfRail, 0f, halfRail);
            BlockoutGeometry.Box(railing, "Rail_Top", from - railExtent + Vector3.up * (height - RailSize), to + railExtent + Vector3.up * height, material, false);
            BlockoutGeometry.Box(railing, "Rail_Middle", from - railExtent + Vector3.up * (height * 0.5f - halfRail), to + railExtent + Vector3.up * (height * 0.5f + halfRail), material, false);

            Vector3 blockerExtent = new Vector3(0.05f, 0f, 0.05f);
            BlockoutGeometry.InvisibleBlocker(railing, "Blocker", from - blockerExtent, to + blockerExtent + Vector3.up * config.RailingBlockHeight);
        }
    }
}
