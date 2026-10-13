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
        private const string MaterialFolder = "Assets/_Project/Materials/Architecture";

        public const string FloorSlab = "Floor_Slab";
        public const string WallSolid = "Wall_Solid";
        public const string WallDoor = "Wall_Door";
        public const string WallWindow = "Wall_Window";
        public const string WallCellBars = "Wall_CellBars";
        public const string WallCellBarsOpen = "Wall_CellBars_Open";
        public const string WallCorner = "Wall_Corner";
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
            SavePiece(WallSolid, root => BuildWallSolid(root, config, materials));
            SavePiece(WallDoor, root => BuildWallDoor(root, config, materials));
            SavePiece(WallWindow, root => BuildWallWindow(root, config, materials));
            SavePiece(WallCellBars, root => BuildCellBars(root, config, materials, false));
            SavePiece(WallCellBarsOpen, root => BuildCellBars(root, config, materials, true));
            SavePiece(WallCorner, root => BuildWallCorner(root, config, materials));
            SavePiece(WallStairGate, root => BuildStairGate(root, config, materials));
            SavePiece(CeilingLamp, root => BuildCeilingLamp(root, config, materials));
            SavePiece(StairCoreBottom, root => BuildStairCore(root, config, materials, StairVariant.Bottom));
            SavePiece(StairCore, root => BuildStairCore(root, config, materials, StairVariant.Middle));
            SavePiece(StairCoreTop, root => BuildStairCore(root, config, materials, StairVariant.Top));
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

            AssetDatabase.SaveAssets();
            Debug.Log($"[ArchitectureKit] Built {AllPieces.Length} kit prefabs in {PrefabFolder}");
        }

        private static readonly string[] AllPieces =
        {
            FloorSlab, WallSolid, WallDoor, WallWindow, WallCellBars, WallCellBarsOpen, WallCorner, WallStairGate, CeilingLamp,
            StairCoreBottom, StairCore, StairCoreTop,
            WallYard, WallYardDoor, WallYardCorner, WallRailing, Watchtower, Floodlight, CoverBlock,
            WallParapet, WallParapetCorner, Helipad,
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

        private static KitMaterials GetOrCreateMaterials()
        {
            return new KitMaterials
            {
                Floor = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Concrete_Floor", new Color(0.33f, 0.33f, 0.35f), 0f, 0.15f),
                Wall = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Concrete_Wall", new Color(0.52f, 0.5f, 0.47f), 0f, 0.1f),
                Metal = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Metal_Dark", new Color(0.2f, 0.21f, 0.22f), 0.8f, 0.45f),
                Glass = BlockoutGeometry.GetOrCreateTransparentMaterial(MaterialFolder, "Glass", new Color(0.65f, 0.75f, 0.8f, 0.18f), 0.9f),
                Lamp = BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, "Lamp_Emissive", new Color(0.9f, 0.85f, 0.75f), new Color(2.2f, 1.9f, 1.5f)),
                DoorPanel = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, "Door_Panel", new Color(0.2f, 0.25f, 0.23f), 0.5f, 0.3f),
            };
        }

        private static void SavePiece(string pieceName, System.Action<Transform> build)
        {
            var root = new GameObject(pieceName);
            try
            {
                build(root.transform);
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

        private static void BuildWallSolid(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.WallThickness * 0.5f;
            BlockoutGeometry.Box(root, "Wall", new Vector3(-half, 0f, -halfThickness), new Vector3(half, config.WallHeight, halfThickness), materials.Wall);
        }

        private static void BuildWallDoor(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.WallThickness * 0.5f;
            float halfDoor = config.DoorWidth * 0.5f;
            float doorHeight = config.DoorHeight;
            float frame = config.DoorFrameWidth;
            float frameDepth = halfThickness + FrameProtrusion;

            BlockoutGeometry.Box(root, "Segment_Left", new Vector3(-half, 0f, -halfThickness), new Vector3(-halfDoor, doorHeight, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Segment_Right", new Vector3(halfDoor, 0f, -halfThickness), new Vector3(half, doorHeight, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Above_Door", new Vector3(-half, doorHeight, -halfThickness), new Vector3(half, config.WallHeight, halfThickness), materials.Wall);

            // The frame is visual only and sits a centimetre inside the opening so its faces never overlap the wall's.
            Transform frameGroup = BlockoutGeometry.Group(root, "Frame");
            BlockoutGeometry.Box(frameGroup, "Jamb_Left", new Vector3(-halfDoor - frame, 0f, -frameDepth), new Vector3(-halfDoor + OverlapInset, doorHeight - OverlapInset, frameDepth), materials.Metal, false);
            BlockoutGeometry.Box(frameGroup, "Jamb_Right", new Vector3(halfDoor - OverlapInset, 0f, -frameDepth), new Vector3(halfDoor + frame, doorHeight - OverlapInset, frameDepth), materials.Metal, false);
            BlockoutGeometry.Box(frameGroup, "Head", new Vector3(-halfDoor - frame, doorHeight - OverlapInset, -frameDepth), new Vector3(halfDoor + frame, doorHeight + frame, frameDepth), materials.Metal, false);

            // The door leaf: the "Door" object is the hinge (on the left jamb) and rotates; it starts closed.
            // It moves, so nothing in it may be static (static batching would freeze it in place).
            const float leafThickness = 0.05f;
            const float gap = 0.02f;
            float leafWidth = config.DoorWidth - 2f * OverlapInset - 2f * gap;
            float leafHeight = doorHeight - OverlapInset - 2f * gap;
            Transform hinge = BlockoutGeometry.Group(root, "Door");
            hinge.localPosition = new Vector3(-halfDoor + OverlapInset + gap, gap, 0f);
            BlockoutGeometry.Box(hinge, "Leaf", new Vector3(0f, 0f, -leafThickness * 0.5f), new Vector3(leafWidth, leafHeight, leafThickness * 0.5f), materials.DoorPanel);
            float handleX = leafWidth - 0.12f;
            const float handleY = 1.0f;
            BlockoutGeometry.Box(hinge, "Handle_Front", new Vector3(handleX - 0.1f, handleY - 0.02f, leafThickness * 0.5f), new Vector3(handleX, handleY + 0.02f, leafThickness * 0.5f + 0.05f), materials.Metal, false);
            BlockoutGeometry.Box(hinge, "Handle_Back", new Vector3(handleX - 0.1f, handleY - 0.02f, -leafThickness * 0.5f - 0.05f), new Vector3(handleX, handleY + 0.02f, -leafThickness * 0.5f), materials.Metal, false);
            foreach (Transform part in hinge.GetComponentsInChildren<Transform>(true))
                part.gameObject.isStatic = false;
            hinge.gameObject.AddComponent<Door>();
        }

        private static void BuildWallWindow(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.WallThickness * 0.5f;
            float halfWindow = config.WindowWidth * 0.5f;
            float sill = config.WindowSillHeight;
            float top = sill + config.WindowHeight;

            BlockoutGeometry.Box(root, "Segment_Left", new Vector3(-half, 0f, -halfThickness), new Vector3(-halfWindow, config.WallHeight, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Segment_Right", new Vector3(halfWindow, 0f, -halfThickness), new Vector3(half, config.WallHeight, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Below_Window", new Vector3(-halfWindow, 0f, -halfThickness), new Vector3(halfWindow, sill, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Above_Window", new Vector3(-halfWindow, top, -halfThickness), new Vector3(halfWindow, config.WallHeight, halfThickness), materials.Wall);

            // Glass on the exterior side blocks the player; bars on the interior side are visual only.
            GameObject glass = BlockoutGeometry.Box(root, "Glass", new Vector3(-halfWindow, sill, 0.02f), new Vector3(halfWindow, top, 0.04f), materials.Glass);
            glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            Transform bars = BlockoutGeometry.Group(root, "Bars");
            float halfBar = config.BarThickness * 0.5f;
            const float barsZ = -0.03f;
            for (int i = 1; i <= config.WindowBarCount; i++)
            {
                float x = -halfWindow + config.WindowWidth * i / (config.WindowBarCount + 1);
                BlockoutGeometry.Box(bars, $"Bar_{i}", new Vector3(x - halfBar, sill, barsZ - halfBar), new Vector3(x + halfBar, top, barsZ + halfBar), materials.Metal, false);
            }
        }

        private static void BuildCellBars(Transform root, BuildingConfig config, KitMaterials materials, bool doorOpen)
        {
            BuildBarWall(root, config, materials, config.CellSize * 0.25f, config.CellDoorWidth, doorOpen);
        }

        /// <summary>
        /// Barred stair gate: a bar wall with an opening in the middle and a gate leaf hinged on its left post.
        /// The leaf ("Gate") is built swung open (rotated -90 degrees); rotation 0 closes it. The lock comes in a later phase.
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
            gate.localRotation = Quaternion.Euler(0f, -90f, 0f);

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

        /// <summary>A fixture against the ceiling of its cell with a point light below it. Pivot at the cell centre, floor level.</summary>
        private static void BuildCeilingLamp(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float ceiling = config.WallHeight;
            const float housingHalf = 0.3f;
            const float panelHalf = 0.25f;
            BlockoutGeometry.Box(root, "Housing", new Vector3(-housingHalf, ceiling - 0.1f, -housingHalf), new Vector3(housingHalf, ceiling, housingHalf), materials.Metal, false);
            GameObject panel = BlockoutGeometry.Box(root, "Panel", new Vector3(-panelHalf, ceiling - 0.11f, -panelHalf), new Vector3(panelHalf, ceiling - 0.1f, panelHalf), materials.Lamp, false);
            panel.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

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

        // ---------------------------------------------------------------- Yard pieces (outdoor layouts)

        /// <summary>Tall concrete yard wall with three strands of barbed wire along the top. Same conventions as Wall_Solid.</summary>
        private static void BuildWallYard(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.YardWallThickness * 0.5f;
            BlockoutGeometry.Box(root, "Wall", new Vector3(-half, 0f, -halfThickness), new Vector3(half, config.YardWallHeight, halfThickness), materials.Wall);
            BarbedWire(root, -half, half, config, materials);
        }

        /// <summary>Yard wall with a wide gateway in the middle.</summary>
        private static void BuildWallYardDoor(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.YardWallThickness * 0.5f;
            float halfGate = config.YardGateWidth * 0.5f;
            float height = config.YardWallHeight;
            BlockoutGeometry.Box(root, "Segment_Left", new Vector3(-half, 0f, -halfThickness), new Vector3(-halfGate, height, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Segment_Right", new Vector3(halfGate, 0f, -halfThickness), new Vector3(half, height, halfThickness), materials.Wall);
            BlockoutGeometry.Box(root, "Above_Gate", new Vector3(-halfGate, config.YardGateHeight, -halfThickness), new Vector3(halfGate, height, halfThickness), materials.Wall);
            BarbedWire(root, -half, half, config, materials);
        }

        private static void BuildWallYardCorner(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float halfPost = config.YardWallThickness * 0.5f + OverlapInset;
            BlockoutGeometry.Box(root, "Post", new Vector3(-halfPost, 0f, -halfPost), new Vector3(halfPost, config.YardWallHeight + 0.5f, halfPost), materials.Wall);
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

            BuildStairCore(BlockoutGeometry.Group(root, "Stairs"), config, materials, StairVariant.Bottom);
            Transform top = BlockoutGeometry.Group(root, "Lookout");
            top.localPosition = new Vector3(0f, lookout, 0f);
            BuildStairCore(top, config, materials, StairVariant.Top);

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
            BlockoutGeometry.Box(root, "Block", new Vector3(-1.2f, 0f, -0.5f), new Vector3(1.2f, 1.2f, 0.5f), materials.Wall);
        }

        // ---------------------------------------------------------------- Roof pieces

        /// <summary>Low roof-edge wall with an invisible blocker above it, so the player cannot jump off the roof.</summary>
        private static void BuildWallParapet(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float half = config.CellSize * 0.5f;
            float halfThickness = config.ParapetThickness * 0.5f;
            BlockoutGeometry.Box(root, "Parapet", new Vector3(-half, 0f, -halfThickness), new Vector3(half, config.ParapetHeight, halfThickness), materials.Wall);
            BlockoutGeometry.InvisibleBlocker(root, "Blocker", new Vector3(-half, config.ParapetHeight, -halfThickness), new Vector3(half, config.RailingBlockHeight, halfThickness));
        }

        private static void BuildWallParapetCorner(Transform root, BuildingConfig config, KitMaterials materials)
        {
            float halfPost = config.ParapetThickness * 0.5f + OverlapInset;
            BlockoutGeometry.Box(root, "Post", new Vector3(-halfPost, 0f, -halfPost), new Vector3(halfPost, config.ParapetHeight + OverlapInset, halfPost), materials.Wall);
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

        private static void BuildWallCorner(Transform root, BuildingConfig config, KitMaterials materials)
        {
            // Slightly thicker than the walls so the post's faces never overlap a wall face.
            float halfPost = config.WallThickness * 0.5f + OverlapInset;
            BlockoutGeometry.Box(root, "Post", new Vector3(-halfPost, 0f, -halfPost), new Vector3(halfPost, config.WallHeight, halfPost), materials.Wall);
        }

        private static void BuildStairCore(Transform root, BuildingConfig config, KitMaterials materials, StairVariant variant)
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

            BlockoutGeometry.Box(root, "Centre_Wall", new Vector3(centreWallMin, 0f, landingEnd), new Vector3(centreWallMax, config.FloorHeight, flightEnd), materials.Wall);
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
