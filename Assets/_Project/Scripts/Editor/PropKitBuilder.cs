using System;
using System.Collections.Generic;
using BreakOut08.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Generates the furniture and prop prefabs (Prefabs/Props/Furniture) from simple boxes, like the architecture kit
    /// (decision 49). Prefabs are overwritten on every run; materials (Materials/Props/Furniture) are only created when
    /// missing, so edits to them are kept. Built automatically by Build Building when a prop is missing.
    ///
    /// Conventions (y = 0 is the floor):
    /// - Wall props: pivot at the middle of a cell edge on the wall line (like the wall pieces); the prop stands on the
    ///   local +Z side, from 0.12 m (clear of the wall and its posts), no deeper than about 1 m and no wider than 2.6 m.
    /// - Centre props: pivot at the cell centre; the long side runs along local X; they fit in one 3 m cell.
    /// Visual boxes have no colliders; each prop gets invisible blocker boxes for its solid footprint.
    /// </summary>
    public static class PropKitBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Prefabs/Props/Furniture";
        private const string MaterialFolder = "Assets/_Project/Materials/Props/Furniture";
        private const string MetalTexturePath = "Assets/_Project/Art/Textures/Prison/Metal_Worn.png";
        private const string MetalNormalPath = "Assets/_Project/Art/Textures/Prison/Metal_Worn_Normal.png";
        private const float Wall = 0.12f;

        private sealed class Mats
        {
            public Material Steel, Painted, Olive, White, Wood, Crate, Fabric, Black, Screen, Paper, Barrel;
            public Material Yellow, Red, Hazard, Glass, Green, Led;
        }

        private static readonly Dictionary<string, Action<Transform, Mats>> Builders = new Dictionary<string, Action<Transform, Mats>>
        {
            // Wall props
            ["Bunk_Bed"] = BunkBed,
            ["Toilet_Sink"] = ToiletSink,
            ["Desk"] = Desk,
            ["Filing_Cabinet"] = FilingCabinet,
            ["Bookshelf"] = Bookshelf,
            ["Notice_Board"] = NoticeBoard,
            ["Locker_Row"] = LockerRow,
            ["Weapon_Locker"] = WeaponLocker,
            ["Ammo_Cabinet"] = AmmoCabinet,
            ["Tactical_Rack"] = TacticalRack,
            ["Riot_Shield_Rack"] = RiotShieldRack,
            ["CCTV_Monitor_Wall"] = MonitorWall,
            ["Control_Panel"] = ControlPanel,
            ["Surveillance_Rack"] = SurveillanceRack,
            ["Medical_Bed"] = MedicalBed,
            ["Medicine_Cabinet"] = MedicineCabinet,
            ["Lab_Counter"] = LabCounter,
            ["Biohazard_Drums"] = BiohazardDrums,
            ["Shelving_Unit"] = ShelvingUnit,
            ["Crates"] = Crates,
            ["Barrels"] = Barrels,
            ["Electrical_Cabinet"] = ElectricalCabinet,
            ["Serving_Counter"] = ServingCounter,
            ["Kitchen_Counter"] = KitchenCounter,
            ["Fridge"] = Fridge,
            ["Shower_Stall"] = ShowerStall,
            ["Washing_Machines"] = WashingMachines,
            ["Bench"] = Bench,
            ["Guard_Desk"] = GuardDesk,
            ["Vending_Machine"] = VendingMachine,
            // Centre props
            ["Mess_Table"] = MessTable,
            ["Table_Chairs"] = TableChairs,
            ["Meeting_Table"] = MeetingTable,
            ["Warden_Desk"] = WardenDesk,
            ["Lab_Table"] = LabTable,
            ["Gurney"] = Gurney,
            ["Crate_Stack"] = CrateStack,
            ["Generator"] = Generator,
            ["Laundry_Cart"] = LaundryCart,
            ["Prep_Table"] = PrepTable,
            ["Bench_Free"] = BenchFree,
            ["Metal_Detector"] = MetalDetector,
            ["Police_Barricade"] = PoliceBarricade,
            ["Papers"] = Papers,
            ["Chair_Overturned"] = ChairOverturned,
        };

        [MenuItem("BreakOut08/Phase 12/Build Props Kit")]
        public static void BuildProps()
        {
            Mats mats = GetOrCreateMaterials();
            BlockoutGeometry.EnsureFolder(PrefabFolder);
            foreach (KeyValuePair<string, Action<Transform, Mats>> prop in Builders)
            {
                var root = new GameObject(prop.Key);
                try
                {
                    prop.Value(root.transform, mats);
                    AddSound(root.transform, prop.Key);
                    MeshMerger.MergePiece(root.transform, $"Prop_{prop.Key}");
                    BoxMeshLibrary.SaveIfDirty();
                    MeshMerger.SaveIfDirty(MeshMerger.KitAssetPath);
                    PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{prop.Key}.prefab");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[PropKit] Built {Builders.Count} prop prefabs in {PrefabFolder}");
        }

        /// <summary>Machines hum: monitors, panels and server racks, and generators (Phase 13).</summary>
        private static void AddSound(Transform root, string propName)
        {
            switch (propName)
            {
                case "CCTV_Monitor_Wall":
                case "Control_Panel":
                case "Surveillance_Rack":
                    root.gameObject.AddComponent<LoopingSound>().Configure(AudioConfig.Loop.Computer, 1f, 8f, false, 1.2f);
                    break;
                case "Generator":
                    root.gameObject.AddComponent<LoopingSound>().Configure(AudioConfig.Loop.Generator, 1f, 16f, false, 0.8f);
                    break;
            }
        }

        public static bool IsComplete()
        {
            foreach (string propName in Builders.Keys)
            {
                if (Load(propName) == null)
                    return false;
            }
            return true;
        }

        public static bool Exists(string propName) => Builders.ContainsKey(propName);

        public static GameObject Load(string propName)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{propName}.prefab");
        }

        // ---------------------------------------------------------------- Materials

        private static Mats GetOrCreateMaterials()
        {
            ArchitectureKitBuilder.EnsureMaterials();
            Material Kit(string materialName) => AssetDatabase.LoadAssetAtPath<Material>($"{ArchitectureKitBuilder.MaterialFolder}/{materialName}.mat");
            return new Mats
            {
                Steel = Lit("Prop_Steel", new Color(0.55f, 0.57f, 0.58f), 0.7f, 0.4f, true),
                Painted = Lit("Prop_PaintedSteel", new Color(0.32f, 0.38f, 0.36f), 0.3f, 0.35f, true),
                Olive = Lit("Prop_Olive", new Color(0.3f, 0.33f, 0.22f), 0.2f, 0.3f, true),
                White = Lit("Prop_White", new Color(0.82f, 0.83f, 0.82f), 0.1f, 0.45f, true),
                Wood = Lit("Prop_Wood", new Color(0.3f, 0.21f, 0.14f), 0f, 0.3f, false),
                Crate = Lit("Prop_Crate", new Color(0.55f, 0.43f, 0.28f), 0f, 0.15f, false),
                Fabric = Lit("Prop_Fabric", new Color(0.32f, 0.36f, 0.42f), 0f, 0.05f, false),
                Black = Lit("Prop_Black", new Color(0.06f, 0.06f, 0.065f), 0.2f, 0.4f, false),
                Screen = Emissive("Prop_Screen", new Color(0.2f, 0.3f, 0.32f), new Color(0.35f, 0.6f, 0.65f)),
                Paper = Lit("Prop_Paper", new Color(0.85f, 0.84f, 0.8f), 0f, 0.1f, false),
                Barrel = Lit("Prop_Barrel", new Color(0.12f, 0.24f, 0.45f), 0.3f, 0.35f, true),
                Yellow = Kit(ArchitectureKitBuilder.LinePaintMaterial),
                Red = Kit(ArchitectureKitBuilder.RedPaintMaterial),
                Hazard = Kit(ArchitectureKitBuilder.HazardMaterial),
                Glass = Kit(ArchitectureKitBuilder.GlassMaterial),
                Green = Kit(ArchitectureKitBuilder.ExitGreenMaterial),
                Led = Kit(ArchitectureKitBuilder.LedMaterial),
            };
        }

        private static Material Lit(string materialName, Color colour, float metallic, float smoothness, bool wornMetal)
        {
            bool isNew = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{materialName}.mat") == null;
            Material material = BlockoutGeometry.GetOrCreateLitMaterial(MaterialFolder, materialName, colour, metallic, smoothness);
            if (isNew && wornMetal)
            {
                var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(MetalTexturePath);
                var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(MetalNormalPath);
                if (albedo != null)
                {
                    material.SetTexture("_BaseMap", albedo);
                    material.SetTexture("_MainTex", albedo);
                }
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                }
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static Material Emissive(string materialName, Color baseColour, Color emission)
        {
            return BlockoutGeometry.GetOrCreateEmissiveMaterial(MaterialFolder, materialName, baseColour, emission);
        }

        // ---------------------------------------------------------------- Helpers

        private static GameObject B(Transform parent, string partName, float x0, float y0, float z0, float x1, float y1, float z1, Material material)
        {
            return BlockoutGeometry.Box(parent, partName, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), material, false);
        }

        private static void Block(Transform parent, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            BlockoutGeometry.InvisibleBlocker(parent, "Blocker", new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        }

        private static Transform Tilted(Transform parent, string groupName, Vector3 position, Vector3 euler)
        {
            Transform group = BlockoutGeometry.Group(parent, groupName);
            group.localPosition = position;
            group.localRotation = Quaternion.Euler(euler);
            return group;
        }

        private static void NoShadow(GameObject part)
        {
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void Chair(Transform parent, float x, float z, float facingYaw, Mats m)
        {
            Transform chair = Tilted(parent, "Chair", new Vector3(x, 0f, z), new Vector3(0f, facingYaw, 0f));
            B(chair, "Seat", -0.22f, 0.43f, -0.22f, 0.22f, 0.48f, 0.22f, m.Black);
            B(chair, "Back", -0.22f, 0.48f, 0.18f, 0.22f, 0.92f, 0.22f, m.Black);
            B(chair, "Post", -0.03f, 0f, -0.03f, 0.03f, 0.43f, 0.03f, m.Steel);
            B(chair, "Foot", -0.25f, 0f, -0.03f, 0.25f, 0.04f, 0.03f, m.Steel);
        }

        // ---------------------------------------------------------------- Wall props

        private static void BunkBed(Transform r, Mats m)
        {
            foreach (float x in new[] { -1f, 0.95f })
                foreach (float z in new[] { Wall, 0.92f })
                    B(r, "Post", x, 0f, z, x + 0.05f, 1.7f, z + 0.05f, m.Steel);
            foreach (float y in new[] { 0.35f, 1.3f })
            {
                B(r, "Frame", -1f, y, Wall, 1f, y + 0.07f, 0.97f, m.Steel);
                B(r, "Mattress", -0.97f, y + 0.07f, Wall + 0.03f, 0.97f, y + 0.2f, 0.94f, m.Fabric);
                B(r, "Pillow", 0.6f, y + 0.2f, Wall + 0.1f, 0.92f, y + 0.28f, 0.86f, m.Paper);
            }
            B(r, "Ladder", 0.7f, 0f, 0.95f, 0.74f, 1.3f, 0.99f, m.Steel);
            Block(r, -1f, 0f, Wall, 1f, 1.7f, 0.97f);
        }

        private static void ToiletSink(Transform r, Mats m)
        {
            B(r, "Toilet_Base", -0.42f, 0f, Wall, -0.04f, 0.38f, 0.62f, m.Steel);
            B(r, "Toilet_Seat", -0.42f, 0.38f, Wall + 0.12f, -0.04f, 0.42f, 0.64f, m.Steel);
            B(r, "Toilet_Back", -0.42f, 0.38f, Wall, -0.04f, 0.7f, Wall + 0.12f, m.Steel);
            B(r, "Sink_Pedestal", 0.15f, 0f, Wall, 0.35f, 0.75f, 0.3f, m.Steel);
            B(r, "Sink", 0.05f, 0.75f, Wall, 0.45f, 0.9f, 0.5f, m.Steel);
            B(r, "Mirror", 0.08f, 1.3f, 0.1f, 0.42f, 1.7f, 0.115f, m.Steel);
            Block(r, -0.45f, 0f, Wall, 0.45f, 0.9f, 0.64f);
        }

        private static void Desk(Transform r, Mats m)
        {
            B(r, "Top", -0.8f, 0.72f, Wall, 0.8f, 0.76f, 0.87f, m.Wood);
            B(r, "Pedestal_Left", -0.78f, 0f, Wall + 0.03f, -0.38f, 0.72f, 0.85f, m.Painted);
            B(r, "Pedestal_Right", 0.38f, 0f, Wall + 0.03f, 0.78f, 0.72f, 0.85f, m.Painted);
            B(r, "Monitor_Stand", -0.04f, 0.76f, 0.28f, 0.04f, 0.88f, 0.34f, m.Black);
            B(r, "Monitor", -0.25f, 0.88f, 0.26f, 0.25f, 1.2f, 0.3f, m.Black);
            NoShadow(B(r, "Screen", -0.23f, 0.9f, 0.3f, 0.23f, 1.18f, 0.305f, m.Screen));
            B(r, "Keyboard", -0.2f, 0.76f, 0.48f, 0.2f, 0.78f, 0.62f, m.Black);
            B(r, "Papers", 0.35f, 0.76f, 0.4f, 0.62f, 0.77f, 0.72f, m.Paper);
            Chair(r, 0f, 1.15f, 180f, m);
            Block(r, -0.8f, 0f, Wall, 0.8f, 0.76f, 0.87f);
        }

        private static void FilingCabinet(Transform r, Mats m)
        {
            foreach (float x in new[] { -0.55f, 0.05f })
            {
                B(r, "Cabinet", x, 0f, Wall, x + 0.5f, 1.3f, 0.72f, m.Painted);
                foreach (float y in new[] { 0.33f, 0.65f, 0.97f })
                    B(r, "Drawer_Line", x + 0.02f, y, 0.72f, x + 0.48f, y + 0.012f, 0.725f, m.Black);
                foreach (float y in new[] { 0.5f, 0.82f, 1.14f })
                    B(r, "Handle", x + 0.18f, y, 0.72f, x + 0.32f, y + 0.025f, 0.745f, m.Steel);
            }
            Block(r, -0.55f, 0f, Wall, 0.55f, 1.3f, 0.72f);
        }

        private static void Bookshelf(Transform r, Mats m)
        {
            B(r, "Side_Left", -0.9f, 0f, Wall, -0.86f, 2f, 0.5f, m.Wood);
            B(r, "Side_Right", 0.86f, 0f, Wall, 0.9f, 2f, 0.5f, m.Wood);
            B(r, "Back", -0.86f, 0f, Wall, 0.86f, 2f, Wall + 0.02f, m.Wood);
            Material[] spines = { m.Red, m.Olive, m.Paper, m.Barrel, m.Wood, m.Black };
            float[] shelves = { 0.02f, 0.5f, 1f, 1.5f, 1.96f };
            for (int s = 0; s < shelves.Length; s++)
            {
                B(r, "Shelf", -0.86f, shelves[s], Wall, 0.86f, shelves[s] + 0.03f, 0.5f, m.Wood);
                if (s == shelves.Length - 1)
                    continue;
                float x = -0.82f;
                for (int b = 0; x < 0.7f; b++)
                {
                    float width = 0.12f + 0.05f * ((s * 3 + b) % 4);
                    float height = 0.28f + 0.04f * ((s + b) % 3);
                    B(r, "Books", x, shelves[s] + 0.03f, Wall + 0.06f, x + width, shelves[s] + 0.03f + height, 0.45f, spines[(s * 2 + b) % spines.Length]);
                    x += width + 0.02f + 0.04f * (b % 2);
                }
            }
            Block(r, -0.9f, 0f, Wall, 0.9f, 2f, 0.5f);
        }

        private static void NoticeBoard(Transform r, Mats m)
        {
            B(r, "Board", -0.7f, 1.2f, 0.1f, 0.7f, 2f, 0.13f, m.Crate);
            B(r, "Frame", -0.73f, 1.17f, 0.1f, 0.73f, 2.03f, 0.12f, m.Steel);
            float[,] papers = { { -0.6f, 1.6f }, { -0.2f, 1.35f }, { 0.15f, 1.65f }, { 0.4f, 1.3f }, { -0.45f, 1.28f } };
            for (int i = 0; i < papers.GetLength(0); i++)
                B(r, "Notice", papers[i, 0], papers[i, 1], 0.13f, papers[i, 0] + 0.21f, papers[i, 1] + 0.28f, 0.134f, m.Paper);
        }

        private static void LockerRow(Transform r, Mats m)
        {
            B(r, "Body", -0.9f, 0f, Wall, 0.9f, 1.9f, 0.62f, m.Painted);
            for (int i = 0; i < 4; i++)
            {
                float x = -0.9f + 0.45f * i;
                if (i > 0)
                    B(r, "Seam", x - 0.006f, 0.02f, 0.62f, x + 0.006f, 1.88f, 0.625f, m.Black);
                for (int v = 0; v < 3; v++)
                    B(r, "Vent", x + 0.12f, 1.6f + v * 0.06f, 0.62f, x + 0.33f, 1.62f + v * 0.06f, 0.625f, m.Black);
                B(r, "Handle", x + 0.36f, 1f, 0.62f, x + 0.39f, 1.15f, 0.64f, m.Steel);
            }
            Block(r, -0.9f, 0f, Wall, 0.9f, 1.9f, 0.62f);
        }

        private static void WeaponLocker(Transform r, Mats m)
        {
            B(r, "Back", -0.5f, 0f, Wall, 0.5f, 2f, Wall + 0.03f, m.Olive);
            B(r, "Side_Left", -0.5f, 0f, Wall, -0.46f, 2f, 0.67f, m.Olive);
            B(r, "Side_Right", 0.46f, 0f, Wall, 0.5f, 2f, 0.67f, m.Olive);
            B(r, "Top", -0.5f, 1.96f, Wall, 0.5f, 2f, 0.67f, m.Olive);
            B(r, "Bottom", -0.5f, 0f, Wall, 0.5f, 0.12f, 0.67f, m.Olive);
            foreach (float x in new[] { -0.3f, -0.1f, 0.1f, 0.3f })
            {
                B(r, "Rifle_Barrel", x - 0.015f, 0.55f, 0.35f, x + 0.015f, 1.75f, 0.38f, m.Black);
                B(r, "Rifle_Body", x - 0.03f, 0.25f, 0.33f, x + 0.03f, 0.9f, 0.42f, m.Black);
                B(r, "Rifle_Stock", x - 0.035f, 0.12f, 0.32f, x + 0.035f, 0.3f, 0.45f, m.Black);
            }
            NoShadow(B(r, "Glass", -0.46f, 0.12f, 0.66f, 0.46f, 1.96f, 0.67f, m.Glass));
            B(r, "Lock", 0.38f, 1f, 0.67f, 0.44f, 1.12f, 0.7f, m.Steel);
            Block(r, -0.5f, 0f, Wall, 0.5f, 2f, 0.67f);
        }

        private static void AmmoCabinet(Transform r, Mats m)
        {
            B(r, "Body", -0.6f, 0f, Wall, 0.6f, 1f, 0.62f, m.Olive);
            B(r, "Label", -0.5f, 0.75f, 0.62f, 0.5f, 0.85f, 0.625f, m.Yellow);
            B(r, "Door_Seam", -0.005f, 0.05f, 0.62f, 0.005f, 0.7f, 0.625f, m.Black);
            B(r, "Ammo_Box_1", -0.5f, 1f, Wall + 0.1f, -0.15f, 1.18f, Wall + 0.35f, m.Olive);
            B(r, "Ammo_Box_2", -0.1f, 1f, Wall + 0.1f, 0.25f, 1.18f, Wall + 0.35f, m.Olive);
            B(r, "Ammo_Box_3", -0.35f, 1.18f, Wall + 0.12f, 0f, 1.36f, Wall + 0.37f, m.Olive);
            Block(r, -0.6f, 0f, Wall, 0.6f, 1.36f, 0.62f);
        }

        private static void TacticalRack(Transform r, Mats m)
        {
            foreach (float x in new[] { -0.9f, 0.86f })
                foreach (float z in new[] { Wall, 0.56f })
                    B(r, "Post", x, 0f, z, x + 0.04f, 1.95f, z + 0.04f, m.Steel);
            foreach (float y in new[] { 0.3f, 1.1f })
                B(r, "Shelf", -0.9f, y, Wall, 0.9f, y + 0.03f, 0.6f, m.Steel);
            B(r, "Hanging_Bar", -0.9f, 1.9f, 0.3f, 0.9f, 1.93f, 0.33f, m.Steel);
            foreach (float x in new[] { -0.55f, 0f, 0.55f })
            {
                B(r, "Vest", x - 0.2f, 1.3f, 0.25f, x + 0.2f, 1.88f, 0.4f, m.Olive);
                B(r, "Helmet", x - 0.13f, 1.13f, 0.22f, x + 0.13f, 1.28f, 0.48f, m.Black);
                B(r, "Boots", x - 0.15f, 0.33f, 0.22f, x + 0.15f, 0.5f, 0.5f, m.Black);
            }
            Block(r, -0.9f, 0f, Wall, 0.9f, 1.95f, 0.6f);
        }

        private static void RiotShieldRack(Transform r, Mats m)
        {
            B(r, "Base", -0.9f, 0f, Wall, 0.9f, 0.1f, 0.55f, m.Steel);
            B(r, "Back_Bar", -0.9f, 1.05f, Wall + 0.02f, 0.9f, 1.1f, Wall + 0.07f, m.Steel);
            foreach (float x in new[] { -0.9f, 0.86f })
                B(r, "Post", x, 0f, Wall, x + 0.04f, 1.1f, Wall + 0.06f, m.Steel);
            foreach (float x in new[] { -0.66f, -0.22f, 0.22f, 0.66f })
            {
                Transform shield = Tilted(r, "Shield", new Vector3(x, 0.1f, 0.42f), new Vector3(-12f, 0f, 0f));
                NoShadow(B(shield, "Panel", -0.25f, 0f, -0.01f, 0.25f, 1f, 0.01f, m.Glass));
                B(shield, "Band", -0.25f, 0.62f, -0.012f, 0.25f, 0.7f, 0.012f, m.Black);
                B(shield, "Handle", -0.06f, 0.4f, -0.08f, 0.06f, 0.5f, -0.01f, m.Black);
            }
            Block(r, -0.9f, 0f, Wall, 0.9f, 1.1f, 0.55f);
        }

        private static void MonitorWall(Transform r, Mats m)
        {
            B(r, "Desk_Front", -1.2f, 0f, Wall, 1.2f, 0.72f, 0.85f, m.Painted);
            B(r, "Desk_Top", -1.22f, 0.72f, Wall, 1.22f, 0.76f, 0.92f, m.Steel);
            B(r, "Frame", -1.2f, 0.9f, Wall, 1.2f, 2.2f, Wall + 0.13f, m.Black);
            foreach (float x in new[] { -0.78f, 0f, 0.78f })
                foreach (float y in new[] { 1.25f, 1.85f })
                    NoShadow(B(r, "Screen", x - 0.36f, y - 0.27f, Wall + 0.13f, x + 0.36f, y + 0.27f, Wall + 0.135f, m.Screen));
            B(r, "Keyboard", -0.25f, 0.76f, 0.55f, 0.25f, 0.78f, 0.7f, m.Black);
            B(r, "Joystick", 0.4f, 0.76f, 0.55f, 0.5f, 0.86f, 0.65f, m.Black);
            Chair(r, 0f, 1.2f, 180f, m);
            Block(r, -1.22f, 0f, Wall, 1.22f, 2.2f, 0.92f);
        }

        private static void ControlPanel(Transform r, Mats m)
        {
            B(r, "Base", -0.9f, 0f, Wall, 0.9f, 0.8f, 0.9f, m.Painted);
            B(r, "Back", -0.9f, 0.8f, Wall, 0.9f, 1.35f, Wall + 0.2f, m.Painted);
            Transform slope = Tilted(r, "Slope", new Vector3(0f, 0.8f, 0.6f), new Vector3(-28f, 0f, 0f));
            B(slope, "Panel", -0.9f, 0f, -0.32f, 0.9f, 0.05f, 0.32f, m.Black);
            Material[] lights = { m.Green, m.Led, m.Yellow, m.Green, m.Green, m.Led, m.Yellow, m.Green };
            for (int i = 0; i < lights.Length; i++)
            {
                float x = -0.75f + (i % 4) * 0.2f;
                float z = i < 4 ? -0.12f : 0.08f;
                NoShadow(B(slope, "Button", x, 0.05f, z, x + 0.06f, 0.07f, z + 0.06f, lights[i]));
            }
            NoShadow(B(slope, "Display", 0.15f, 0.05f, -0.2f, 0.8f, 0.055f, 0.2f, m.Screen));
            Block(r, -0.9f, 0f, Wall, 0.9f, 1.35f, 0.9f);
        }

        private static void SurveillanceRack(Transform r, Mats m)
        {
            foreach (float x in new[] { -0.62f, 0.02f })
            {
                B(r, "Rack", x, 0f, Wall, x + 0.6f, 2f, 0.92f, m.Black);
                for (int u = 0; u < 8; u++)
                {
                    float y = 0.2f + u * 0.21f;
                    B(r, "Unit", x + 0.04f, y, 0.92f, x + 0.56f, y + 0.15f, 0.93f, m.Steel);
                    NoShadow(B(r, "LED", x + 0.45f, y + 0.05f, 0.93f, x + 0.48f, y + 0.08f, 0.935f, u % 3 == 0 ? m.Led : m.Green));
                }
            }
            Block(r, -0.62f, 0f, Wall, 0.62f, 2f, 0.92f);
        }

        private static void MedicalBed(Transform r, Mats m)
        {
            B(r, "Frame", -1f, 0.5f, 0.15f, 1f, 0.58f, 1f, m.Steel);
            foreach (float x in new[] { -0.95f, 0.9f })
                foreach (float z in new[] { 0.18f, 0.92f })
                    B(r, "Leg", x, 0f, z, x + 0.05f, 0.5f, z + 0.05f, m.Steel);
            B(r, "Mattress", -0.98f, 0.58f, 0.17f, 0.98f, 0.7f, 0.98f, m.White);
            B(r, "Pillow", 0.6f, 0.7f, 0.25f, 0.93f, 0.78f, 0.9f, m.White);
            B(r, "Headboard", 0.95f, 0.5f, 0.15f, 1f, 1.05f, 1f, m.Steel);
            B(r, "Rail", -0.6f, 0.75f, 0.98f, 0.6f, 0.78f, 1f, m.Steel);
            B(r, "IV_Pole", 1.1f, 0f, 0.6f, 1.13f, 1.9f, 0.63f, m.Steel);
            NoShadow(B(r, "IV_Bag", 1.06f, 1.55f, 0.57f, 1.17f, 1.78f, 0.66f, m.Glass));
            Block(r, -1f, 0f, 0.15f, 1f, 0.78f, 1f);
        }

        private static void MedicineCabinet(Transform r, Mats m)
        {
            B(r, "Body", -0.5f, 0f, Wall, 0.5f, 1.9f, 0.5f, m.White);
            Material[] bottles = { m.Barrel, m.Red, m.Paper, m.Olive };
            foreach (float y in new[] { 0.95f, 1.35f, 1.7f })
                for (int i = 0; i < 6; i++)
                    B(r, "Bottle", -0.4f + i * 0.14f, y, 0.3f, -0.33f + i * 0.14f, y + 0.14f + 0.03f * (i % 2), 0.38f, bottles[(i + (int)(y * 10)) % bottles.Length]);
            NoShadow(B(r, "Glass", -0.46f, 0.9f, 0.5f, 0.46f, 1.85f, 0.51f, m.Glass));
            B(r, "Cross", -0.05f, 0.5f, 0.5f, 0.05f, 0.8f, 0.505f, m.Red);
            B(r, "Cross_Bar", -0.15f, 0.6f, 0.5f, 0.15f, 0.7f, 0.505f, m.Red);
            Block(r, -0.5f, 0f, Wall, 0.5f, 1.9f, 0.51f);
        }

        private static void LabCounter(Transform r, Mats m)
        {
            B(r, "Base", -1.2f, 0f, Wall, 1.2f, 0.9f, 0.8f, m.White);
            B(r, "Top", -1.22f, 0.9f, Wall, 1.22f, 0.95f, 0.82f, m.Black);
            B(r, "Sink", 0.3f, 0.95f, 0.3f, 0.8f, 0.952f, 0.65f, m.Steel);
            B(r, "Tap", 0.53f, 0.95f, 0.18f, 0.57f, 1.25f, 0.22f, m.Steel);
            B(r, "Upper_Cabinet", -1.2f, 1.5f, Wall, 1.2f, 2.1f, 0.47f, m.White);
            B(r, "Microscope_Base", -0.9f, 0.95f, 0.35f, -0.65f, 1f, 0.6f, m.Black);
            B(r, "Microscope_Arm", -0.82f, 1f, 0.4f, -0.74f, 1.35f, 0.48f, m.Black);
            foreach (float x in new[] { -0.4f, -0.25f, -0.1f })
                NoShadow(B(r, "Beaker", x, 0.95f, 0.5f, x + 0.08f, 1.1f, 0.58f, m.Glass));
            Block(r, -1.22f, 0f, Wall, 1.22f, 0.95f, 0.82f);
        }

        private static void BiohazardDrums(Transform r, Mats m)
        {
            foreach (float x in new[] { -0.65f, 0f, 0.65f })
            {
                B(r, "Drum", x - 0.27f, 0f, 0.16f, x + 0.27f, 0.9f, 0.7f, m.Yellow);
                foreach (float y in new[] { 0.28f, 0.6f })
                    B(r, "Ring", x - 0.285f, y, 0.145f, x + 0.285f, y + 0.04f, 0.715f, m.Black);
                B(r, "Symbol", x - 0.1f, 0.4f, 0.7f, x + 0.1f, 0.55f, 0.705f, m.Red);
            }
            Block(r, -0.95f, 0f, 0.15f, 0.95f, 0.9f, 0.72f);
        }

        private static void ShelvingUnit(Transform r, Mats m)
        {
            foreach (float x in new[] { -1f, 0.96f })
                foreach (float z in new[] { Wall, 0.62f })
                    B(r, "Post", x, 0f, z, x + 0.04f, 2f, z + 0.04f, m.Steel);
            Material[] goods = { m.Crate, m.Paper, m.Barrel, m.Crate, m.Olive };
            float[] shelves = { 0.1f, 0.75f, 1.4f, 1.97f };
            for (int s = 0; s < shelves.Length; s++)
            {
                B(r, "Shelf", -1f, shelves[s], Wall, 1f, shelves[s] + 0.03f, 0.66f, m.Steel);
                if (s == shelves.Length - 1)
                    continue;
                float x = -0.95f;
                for (int b = 0; x < 0.75f; b++)
                {
                    float width = 0.3f + 0.1f * ((s + b) % 3);
                    float height = 0.25f + 0.08f * ((s * 2 + b) % 3);
                    B(r, "Box", x, shelves[s] + 0.03f, Wall + 0.05f, x + width, shelves[s] + 0.03f + height, 0.6f, goods[(s + b * 2) % goods.Length]);
                    x += width + 0.05f;
                }
            }
            Block(r, -1f, 0f, Wall, 1f, 2f, 0.66f);
        }

        private static void Crates(Transform r, Mats m)
        {
            BlockoutGeometry.Box(r, "Crate_A", new Vector3(-0.65f, 0f, 0.15f), new Vector3(0.05f, 0.7f, 0.85f), m.Crate);
            BlockoutGeometry.Box(r, "Crate_B", new Vector3(0.12f, 0f, 0.2f), new Vector3(0.72f, 0.6f, 0.8f), m.Crate);
            BlockoutGeometry.Box(r, "Crate_C", new Vector3(-0.55f, 0.7f, 0.25f), new Vector3(-0.05f, 1.2f, 0.75f), m.Crate);
            B(r, "Slat_A", -0.65f, 0.3f, 0.85f, 0.05f, 0.36f, 0.86f, m.Wood);
            B(r, "Slat_B", 0.12f, 0.25f, 0.8f, 0.72f, 0.31f, 0.81f, m.Wood);
        }

        private static void Barrels(Transform r, Mats m)
        {
            foreach (float x in new[] { -0.62f, 0f, 0.62f })
            {
                B(r, "Barrel", x - 0.27f, 0f, 0.16f, x + 0.27f, 0.9f, 0.7f, m.Barrel);
                foreach (float y in new[] { 0.3f, 0.6f, 0.86f })
                    B(r, "Ring", x - 0.285f, y, 0.145f, x + 0.285f, y + 0.035f, 0.715f, m.Steel);
            }
            Block(r, -0.9f, 0f, 0.15f, 0.9f, 0.9f, 0.72f);
        }

        private static void ElectricalCabinet(Transform r, Mats m)
        {
            B(r, "Body", -0.6f, 0f, Wall, 0.6f, 2f, 0.52f, m.Painted);
            B(r, "Door_Seam", -0.005f, 0.05f, 0.52f, 0.005f, 1.95f, 0.525f, m.Black);
            B(r, "Warning", -0.4f, 1.5f, 0.52f, -0.15f, 1.75f, 0.525f, m.Yellow);
            B(r, "Vent", 0.15f, 0.2f, 0.52f, 0.45f, 0.4f, 0.525f, m.Black);
            NoShadow(B(r, "Indicator", 0.4f, 1.6f, 0.52f, 0.45f, 1.65f, 0.53f, m.Green));
            B(r, "Conduit", -0.05f, 2f, 0.25f, 0.05f, 3.7f, 0.35f, m.Steel);
            Block(r, -0.6f, 0f, Wall, 0.6f, 2f, 0.52f);
        }

        private static void ServingCounter(Transform r, Mats m)
        {
            B(r, "Body", -1.2f, 0f, Wall, 1.2f, 0.95f, 0.85f, m.Steel);
            B(r, "Top", -1.22f, 0.95f, Wall, 1.22f, 0.98f, 0.88f, m.Steel);
            foreach (float x in new[] { -0.8f, 0f, 0.8f })
                B(r, "Tray", x - 0.3f, 0.975f, 0.3f, x + 0.3f, 0.982f, 0.7f, m.Black);
            NoShadow(B(r, "Sneeze_Guard", -1.15f, 1.15f, 0.75f, 1.15f, 1.5f, 0.77f, m.Glass));
            foreach (float x in new[] { -1.15f, 1.12f })
                B(r, "Guard_Post", x, 0.98f, 0.74f, x + 0.03f, 1.5f, 0.78f, m.Steel);
            Block(r, -1.22f, 0f, Wall, 1.22f, 0.98f, 0.88f);
        }

        private static void KitchenCounter(Transform r, Mats m)
        {
            B(r, "Base", -1.2f, 0f, Wall, 1.2f, 0.9f, 0.8f, m.Steel);
            B(r, "Top", -1.22f, 0.9f, Wall, 1.22f, 0.94f, 0.82f, m.Steel);
            foreach (float x in new[] { -1f, -0.55f })
                foreach (float z in new[] { 0.25f, 0.55f })
                    B(r, "Burner", x, 0.94f, z, x + 0.3f, 0.95f, z + 0.22f, m.Black);
            B(r, "Pot", 0.2f, 0.94f, 0.35f, 0.5f, 1.15f, 0.65f, m.Steel);
            B(r, "Hood", -1.1f, 2f, Wall, -0.2f, 2.3f, 0.7f, m.Steel);
            B(r, "Doors_Line", -1.18f, 0.45f, 0.8f, 1.18f, 0.46f, 0.805f, m.Black);
            Block(r, -1.22f, 0f, Wall, 1.22f, 0.94f, 0.82f);
        }

        private static void Fridge(Transform r, Mats m)
        {
            B(r, "Body", -0.45f, 0f, Wall, 0.45f, 2f, 0.85f, m.Steel);
            B(r, "Seam", -0.43f, 1.3f, 0.85f, 0.43f, 1.31f, 0.855f, m.Black);
            B(r, "Handle_Top", 0.35f, 1.4f, 0.85f, 0.38f, 1.8f, 0.89f, m.Black);
            B(r, "Handle_Bottom", 0.35f, 0.7f, 0.85f, 0.38f, 1.2f, 0.89f, m.Black);
            Block(r, -0.45f, 0f, Wall, 0.45f, 2f, 0.85f);
        }

        private static void ShowerStall(Transform r, Mats m)
        {
            BlockoutGeometry.Box(r, "Partition_Left", new Vector3(-0.78f, 0f, Wall), new Vector3(-0.74f, 2f, 1f), m.White);
            BlockoutGeometry.Box(r, "Partition_Right", new Vector3(0.74f, 0f, Wall), new Vector3(0.78f, 2f, 1f), m.White);
            B(r, "Back_Tiles", -0.74f, 0f, Wall, 0.74f, 2f, Wall + 0.02f, m.White);
            B(r, "Pipe", -0.02f, 1.4f, Wall + 0.02f, 0.02f, 2.1f, Wall + 0.06f, m.Steel);
            B(r, "Arm", -0.02f, 2.06f, Wall + 0.02f, 0.02f, 2.1f, 0.35f, m.Steel);
            B(r, "Head", -0.08f, 2f, 0.28f, 0.08f, 2.06f, 0.42f, m.Steel);
            B(r, "Valve", -0.06f, 1.15f, Wall + 0.02f, 0.06f, 1.25f, Wall + 0.07f, m.Steel);
            B(r, "Drain", -0.1f, 0f, 0.5f, 0.1f, 0.004f, 0.7f, m.Black);
        }

        private static void WashingMachines(Transform r, Mats m)
        {
            foreach (float x in new[] { -0.35f, 0.35f })
            {
                B(r, "Body", x - 0.32f, 0f, Wall, x + 0.32f, 0.9f, 0.77f, m.White);
                B(r, "Door", x - 0.18f, 0.27f, 0.77f, x + 0.18f, 0.63f, 0.785f, m.Black);
                NoShadow(B(r, "Window", x - 0.13f, 0.32f, 0.785f, x + 0.13f, 0.58f, 0.79f, m.Glass));
                B(r, "Controls", x - 0.3f, 0.8f, 0.77f, x + 0.3f, 0.88f, 0.775f, m.Steel);
            }
            Block(r, -0.67f, 0f, Wall, 0.67f, 0.9f, 0.79f);
        }

        private static void Bench(Transform r, Mats m)
        {
            B(r, "Seat", -1f, 0.42f, 0.15f, 1f, 0.47f, 0.55f, m.Steel);
            foreach (float x in new[] { -0.9f, 0.85f })
                B(r, "Leg", x, 0f, 0.2f, x + 0.05f, 0.42f, 0.5f, m.Steel);
            Block(r, -1f, 0f, 0.15f, 1f, 0.47f, 0.55f);
        }

        private static void GuardDesk(Transform r, Mats m)
        {
            B(r, "Front", -0.9f, 0f, 0.7f, 0.9f, 1.1f, 0.8f, m.Painted);
            B(r, "Side_Left", -0.9f, 0f, Wall, -0.85f, 1.1f, 0.8f, m.Painted);
            B(r, "Side_Right", 0.85f, 0f, Wall, 0.9f, 1.1f, 0.8f, m.Painted);
            B(r, "Top", -0.95f, 1.1f, Wall, 0.95f, 1.14f, 0.85f, m.Wood);
            B(r, "Monitor", -0.3f, 1.14f, 0.3f, 0.2f, 1.45f, 0.34f, m.Black);
            NoShadow(B(r, "Screen", -0.28f, 1.16f, 0.34f, 0.18f, 1.43f, 0.345f, m.Screen));
            B(r, "Logbook", 0.35f, 1.14f, 0.4f, 0.65f, 1.17f, 0.65f, m.Red);
            Block(r, -0.95f, 0f, Wall, 0.95f, 1.14f, 0.85f);
        }

        private static void VendingMachine(Transform r, Mats m)
        {
            B(r, "Body", -0.45f, 0f, Wall, 0.45f, 1.9f, 0.92f, m.Red);
            NoShadow(B(r, "Window", -0.38f, 0.6f, 0.92f, 0.15f, 1.8f, 0.925f, m.Screen));
            B(r, "Buttons", 0.2f, 1.1f, 0.92f, 0.38f, 1.6f, 0.93f, m.Black);
            B(r, "Slot", -0.35f, 0.15f, 0.92f, 0.1f, 0.4f, 0.93f, m.Black);
            Block(r, -0.45f, 0f, Wall, 0.45f, 1.9f, 0.92f);
        }

        // ---------------------------------------------------------------- Centre props

        private static void MessTable(Transform r, Mats m)
        {
            B(r, "Top", -1.2f, 0.74f, -0.4f, 1.2f, 0.78f, 0.4f, m.Steel);
            foreach (float x in new[] { -0.9f, 0.85f })
                B(r, "Leg", x, 0f, -0.05f, x + 0.05f, 0.74f, 0.05f, m.Steel);
            foreach (float z in new[] { -0.9f, 0.6f })
                B(r, "Bench", -1.2f, 0.42f, z, 1.2f, 0.46f, z + 0.3f, m.Steel);
            B(r, "Bench_Bar", -0.9f, 0.2f, -0.9f, 0.9f, 0.24f, 0.9f, m.Steel);
            B(r, "Tray", -0.8f, 0.78f, -0.3f, -0.45f, 0.79f, -0.05f, m.Black);
            B(r, "Tray", 0.3f, 0.78f, 0.05f, 0.65f, 0.79f, 0.3f, m.Black);
            Block(r, -1.25f, 0f, -0.95f, 1.25f, 0.78f, 0.95f);
        }

        private static void TableChairs(Transform r, Mats m)
        {
            B(r, "Top", -0.8f, 0.72f, -0.45f, 0.8f, 0.76f, 0.45f, m.Wood);
            foreach (float x in new[] { -0.75f, 0.7f })
                foreach (float z in new[] { -0.4f, 0.35f })
                    B(r, "Leg", x, 0f, z, x + 0.05f, 0.72f, z + 0.05f, m.Steel);
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                Chair(r, x, -0.75f, 0f, m);
                Chair(r, x, 0.75f, 180f, m);
            }
            Block(r, -0.85f, 0f, -1f, 0.85f, 0.8f, 1f);
        }

        private static void MeetingTable(Transform r, Mats m)
        {
            B(r, "Top", -1.2f, 0.72f, -0.6f, 1.2f, 0.77f, 0.6f, m.Wood);
            B(r, "Base", -0.9f, 0f, -0.2f, 0.9f, 0.72f, 0.2f, m.Wood);
            foreach (float x in new[] { -0.75f, 0f, 0.75f })
            {
                Chair(r, x, -0.95f, 0f, m);
                Chair(r, x, 0.95f, 180f, m);
            }
            B(r, "Papers", -0.3f, 0.77f, -0.2f, 0.1f, 0.78f, 0.15f, m.Paper);
            Block(r, -1.25f, 0f, -1.2f, 1.25f, 0.8f, 1.2f);
        }

        private static void WardenDesk(Transform r, Mats m)
        {
            B(r, "Top", -1f, 0.75f, -0.45f, 1f, 0.8f, 0.45f, m.Wood);
            B(r, "Front", -1f, 0f, -0.45f, 1f, 0.75f, -0.4f, m.Wood);
            B(r, "Pedestal_Left", -0.98f, 0f, -0.4f, -0.55f, 0.75f, 0.43f, m.Wood);
            B(r, "Pedestal_Right", 0.55f, 0f, -0.4f, 0.98f, 0.75f, 0.43f, m.Wood);
            B(r, "Lamp_Base", 0.6f, 0.8f, -0.25f, 0.75f, 0.83f, -0.1f, m.Steel);
            B(r, "Lamp_Shade", 0.58f, 1.1f, -0.27f, 0.8f, 1.2f, -0.05f, m.Olive);
            B(r, "Lamp_Stem", 0.66f, 0.83f, -0.2f, 0.69f, 1.1f, -0.17f, m.Steel);
            B(r, "Files", -0.6f, 0.8f, -0.2f, -0.2f, 0.88f, 0.1f, m.Paper);
            B(r, "Chair_Seat", -0.3f, 0.45f, 0.65f, 0.3f, 0.52f, 1.2f, m.Black);
            B(r, "Chair_Back", -0.3f, 0.52f, 1.13f, 0.3f, 1.25f, 1.2f, m.Black);
            Block(r, -1f, 0f, -0.45f, 1f, 0.88f, 0.45f);
        }

        private static void LabTable(Transform r, Mats m)
        {
            B(r, "Base", -1f, 0f, -0.5f, 1f, 0.9f, 0.5f, m.White);
            B(r, "Top", -1.02f, 0.9f, -0.52f, 1.02f, 0.95f, 0.52f, m.Black);
            B(r, "Centrifuge", -0.8f, 0.95f, -0.3f, -0.4f, 1.2f, 0.1f, m.White);
            B(r, "Rack", 0.1f, 0.95f, -0.35f, 0.6f, 1.05f, -0.15f, m.Steel);
            foreach (float x in new[] { 0.15f, 0.28f, 0.41f, 0.54f })
                NoShadow(B(r, "Tube", x, 1.05f, -0.28f, x + 0.03f, 1.18f, -0.22f, m.Glass));
            NoShadow(B(r, "Flask", 0.3f, 0.95f, 0.1f, 0.45f, 1.2f, 0.25f, m.Glass));
            B(r, "Biohazard_Bin", 0.7f, 0.95f, 0.15f, 0.9f, 1.15f, 0.35f, m.Yellow);
            Block(r, -1.02f, 0f, -0.52f, 1.02f, 0.95f, 0.52f);
        }

        private static void Gurney(Transform r, Mats m)
        {
            B(r, "Frame", -1f, 0.6f, -0.35f, 1f, 0.65f, 0.35f, m.Steel);
            foreach (float x in new[] { -0.92f, 0.88f })
                foreach (float z in new[] { -0.32f, 0.28f })
                {
                    B(r, "Leg", x, 0.08f, z, x + 0.04f, 0.6f, z + 0.04f, m.Steel);
                    B(r, "Wheel", x - 0.02f, 0f, z - 0.02f, x + 0.06f, 0.08f, z + 0.06f, m.Black);
                }
            B(r, "Sheet", -0.97f, 0.65f, -0.34f, 0.97f, 0.72f, 0.34f, m.White);
            B(r, "Sheet_Fold", 0.5f, 0.72f, -0.34f, 0.97f, 0.76f, 0.34f, m.Paper);
            Block(r, -1f, 0f, -0.36f, 1f, 0.76f, 0.36f);
        }

        private static void CrateStack(Transform r, Mats m)
        {
            B(r, "Pallet", -0.6f, 0f, -0.6f, 0.6f, 0.12f, 0.6f, m.Wood);
            BlockoutGeometry.Box(r, "Crate_1", new Vector3(-0.58f, 0.12f, -0.58f), new Vector3(0f, 0.67f, 0f), m.Crate);
            BlockoutGeometry.Box(r, "Crate_2", new Vector3(0.02f, 0.12f, -0.58f), new Vector3(0.58f, 0.67f, 0f), m.Crate);
            BlockoutGeometry.Box(r, "Crate_3", new Vector3(-0.58f, 0.12f, 0.02f), new Vector3(0.58f, 0.6f, 0.58f), m.Crate);
            BlockoutGeometry.Box(r, "Crate_4", new Vector3(-0.4f, 0.67f, -0.5f), new Vector3(0.2f, 1.15f, 0.05f), m.Crate);
            Block(r, -0.6f, 0f, -0.6f, 0.6f, 0.12f, 0.6f);
        }

        private static void Generator(Transform r, Mats m)
        {
            B(r, "Skid", -1.1f, 0f, -0.55f, 1.1f, 0.15f, 0.55f, m.Black);
            B(r, "Body", -1f, 0.15f, -0.5f, 0.75f, 1.25f, 0.5f, m.Yellow);
            B(r, "Radiator", 0.75f, 0.2f, -0.45f, 1f, 1.2f, 0.45f, m.Black);
            B(r, "Panel", -0.9f, 0.6f, -0.52f, -0.4f, 1f, -0.5f, m.Steel);
            NoShadow(B(r, "Indicator", -0.8f, 0.85f, -0.53f, -0.75f, 0.9f, -0.52f, m.Green));
            B(r, "Exhaust", 0.5f, 1.25f, 0.1f, 0.6f, 2.1f, 0.2f, m.Steel);
            Block(r, -1.1f, 0f, -0.55f, 1.1f, 1.25f, 0.55f);
        }

        private static void LaundryCart(Transform r, Mats m)
        {
            B(r, "Body", -0.5f, 0.15f, -0.3f, 0.5f, 0.9f, 0.3f, m.Fabric);
            B(r, "Rim", -0.52f, 0.88f, -0.32f, 0.52f, 0.92f, 0.32f, m.Steel);
            B(r, "Laundry", -0.45f, 0.9f, -0.25f, 0.45f, 0.98f, 0.25f, m.Paper);
            foreach (float x in new[] { -0.45f, 0.4f })
                foreach (float z in new[] { -0.25f, 0.2f })
                    B(r, "Wheel", x, 0f, z, x + 0.06f, 0.15f, z + 0.06f, m.Black);
            Block(r, -0.52f, 0f, -0.32f, 0.52f, 0.95f, 0.32f);
        }

        private static void PrepTable(Transform r, Mats m)
        {
            B(r, "Top", -1f, 0.88f, -0.45f, 1f, 0.92f, 0.45f, m.Steel);
            B(r, "Shelf", -0.95f, 0.2f, -0.4f, 0.95f, 0.23f, 0.4f, m.Steel);
            foreach (float x in new[] { -0.97f, 0.93f })
                foreach (float z in new[] { -0.42f, 0.38f })
                    B(r, "Leg", x, 0f, z, x + 0.04f, 0.88f, z + 0.04f, m.Steel);
            B(r, "Pot", -0.6f, 0.92f, -0.2f, -0.25f, 1.15f, 0.15f, m.Steel);
            B(r, "Board", 0.1f, 0.92f, -0.25f, 0.6f, 0.94f, 0.1f, m.Wood);
            Block(r, -1f, 0f, -0.45f, 1f, 0.95f, 0.45f);
        }

        private static void BenchFree(Transform r, Mats m)
        {
            B(r, "Seat", -1f, 0.42f, -0.2f, 1f, 0.47f, 0.2f, m.Steel);
            foreach (float x in new[] { -0.9f, 0.85f })
                B(r, "Leg", x, 0f, -0.15f, x + 0.05f, 0.42f, 0.15f, m.Steel);
            Block(r, -1f, 0f, -0.2f, 1f, 0.47f, 0.2f);
        }

        /// <summary>Walk-through metal detector: walked through along local Z; only its two side posts block.</summary>
        private static void MetalDetector(Transform r, Mats m)
        {
            BlockoutGeometry.Box(r, "Post_Left", new Vector3(-0.72f, 0f, -0.3f), new Vector3(-0.52f, 2.1f, 0.3f), m.White);
            BlockoutGeometry.Box(r, "Post_Right", new Vector3(0.52f, 0f, -0.3f), new Vector3(0.72f, 2.1f, 0.3f), m.White);
            B(r, "Top", -0.72f, 2.1f, -0.3f, 0.72f, 2.3f, 0.3f, m.White);
            B(r, "Panel", -0.25f, 2.12f, -0.31f, 0.25f, 2.28f, -0.3f, m.Black);
            NoShadow(B(r, "Light_Green", -0.15f, 2.17f, -0.32f, -0.05f, 2.23f, -0.31f, m.Green));
            NoShadow(B(r, "Light_Red", 0.05f, 2.17f, -0.32f, 0.15f, 2.23f, -0.31f, m.Led));
            B(r, "Base_Left", -0.75f, 0f, -0.35f, -0.49f, 0.04f, 0.35f, m.Black);
            B(r, "Base_Right", 0.49f, 0f, -0.35f, 0.75f, 0.04f, 0.35f, m.Black);
        }

        private static void PoliceBarricade(Transform r, Mats m)
        {
            foreach (float x in new[] { -1.1f, 1.04f })
            {
                Transform legA = Tilted(r, "Leg", new Vector3(x + 0.03f, 0f, 0f), new Vector3(15f, 0f, 0f));
                B(legA, "Board", -0.03f, 0f, -0.03f, 0.03f, 1.1f, 0.03f, m.Steel);
                Transform legB = Tilted(r, "Leg", new Vector3(x + 0.03f, 0f, 0f), new Vector3(-15f, 0f, 0f));
                B(legB, "Board", -0.03f, 0f, -0.03f, 0.03f, 1.1f, 0.03f, m.Steel);
            }
            B(r, "Board_Top", -1.2f, 0.82f, -0.03f, 1.2f, 1.02f, 0.03f, m.Hazard);
            B(r, "Board_Low", -1.2f, 0.45f, -0.03f, 1.2f, 0.6f, 0.03f, m.Hazard);
            B(r, "Lamp", -0.08f, 1.02f, -0.06f, 0.08f, 1.12f, 0.06f, m.Yellow);
            Block(r, -1.2f, 0f, -0.3f, 1.2f, 1.1f, 0.3f);
        }

        /// <summary>Scattered papers on the floor (story clutter); no collider.</summary>
        private static void Papers(Transform r, Mats m)
        {
            float[,] sheets = { { -0.7f, -0.3f, 10f }, { -0.3f, 0.2f, 55f }, { 0.1f, -0.5f, -20f }, { 0.5f, 0.35f, 80f }, { 0.75f, -0.15f, 30f }, { -0.05f, 0.6f, -60f } };
            for (int i = 0; i < sheets.GetLength(0); i++)
            {
                Transform sheet = Tilted(r, "Sheet", new Vector3(sheets[i, 0], 0.002f + i * 0.0006f, sheets[i, 1]), new Vector3(0f, sheets[i, 2], 0f));
                B(sheet, "Paper", -0.105f, 0f, -0.15f, 0.105f, 0.002f, 0.15f, m.Paper);
            }
        }

        /// <summary>A chair knocked over on its back (story clutter).</summary>
        private static void ChairOverturned(Transform r, Mats m)
        {
            Transform chair = Tilted(r, "Fallen", new Vector3(0.1f, 0.22f, -0.1f), new Vector3(90f, 35f, 0f));
            B(chair, "Seat", -0.22f, -0.02f, -0.22f, 0.22f, 0.03f, 0.22f, m.Black);
            B(chair, "Back", -0.22f, 0.03f, 0.18f, 0.22f, 0.47f, 0.22f, m.Black);
            B(chair, "Post", -0.03f, -0.45f, -0.03f, 0.03f, -0.02f, 0.03f, m.Steel);
            Block(r, -0.35f, 0f, -0.45f, 0.45f, 0.45f, 0.35f);
        }
    }
}
