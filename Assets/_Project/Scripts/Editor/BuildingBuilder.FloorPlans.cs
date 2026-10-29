using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BreakOut08.Environment;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Phase 16: a "YOU ARE HERE" floor plan on the wall where the player enters each indoor floor (outside the stair
    /// arrival; on B2 just outside the spawn room). The map is drawn from the layout: rooms, walls, doorways, windows,
    /// both stair gates and stair blocks drawn alike (it never shows which stair is the real one), and a red dot where
    /// the player stands. It is turned so the direction the reader faces is "up". Texture Art/Textures/FloorPlans/
    /// FloorPlan_{ID}.png and unlit material Materials/Props/FloorPlans/FloorPlan_{ID}.mat, rewritten every build.
    /// </summary>
    public static partial class BuildingBuilder
    {
        private const string FloorPlanTextureFolder = "Assets/_Project/Art/Textures/FloorPlans";
        private const string FloorPlanMaterialFolder = "Assets/_Project/Materials/Props/FloorPlans";
        private const string FloorPlanQuadPath = "Assets/_Project/Art/Meshes/FloorPlanQuad.asset";
        private const int PlanPixelsPerCell = 24;
        private const int PlanMargin = 16;
        private const float PlanMetresPerCell = 0.05f;
        private const float PlanCentreHeight = 1.55f;

        private static readonly Color PlanBackground = new Color(0.06f, 0.08f, 0.1f);
        private static readonly Color PlanFloor = new Color(0.3f, 0.36f, 0.4f);
        private static readonly Color PlanWall = new Color(0.02f, 0.025f, 0.03f);
        private static readonly Color PlanWindow = new Color(0.45f, 0.65f, 0.8f);
        private static readonly Color PlanBars = new Color(0.12f, 0.14f, 0.16f);
        private static readonly Color PlanStairs = new Color(0.85f, 0.62f, 0.08f);
        private static readonly Color PlanArrival = new Color(0.45f, 0.5f, 0.55f);
        private static readonly Color PlanHere = new Color(0.95f, 0.12f, 0.08f);

        private static void PlaceFloorPlan(Transform floor, FloorPlan plan, BuildingConfig config, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, SceneLinks links, StringBuilder signature)
        {
            FloorGrid grid = plan.Grid;
            if (!FindPlanAnchor(plan, rooms, out Vector2Int here, out Vector2Int facing))
                return;
            // In the room the player enters; failing that (B2's corridor is all cell bars and fittings), in the room
            // they come from (the spawn room), so the map is read before leaving it.
            if (!FindPlanWall(grid, rooms, usedSlots, here, facing, out Vector2Int wallCell, out Vector2Int wall)
                && !FindPlanWall(grid, rooms, usedSlots, here - facing, -facing, out wallCell, out wall))
            {
                Debug.LogWarning($"[BuildingBuilder] {plan.Layout.FloorId}: no free wall near the floor's entry for its floor plan.");
                return;
            }
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font == null)
                return;
            usedSlots.Add((wallCell, wall));

            // The reader faces the wall, so the wall's direction is "up" on the map.
            // The red dot marks where the reader stands: the cell in front of the plan.
            Texture2D texture = DrawFloorPlan(plan, wallCell, wall, out Vector2 size);
            Material material = FloorPlanMaterial(plan.Layout.FloorId, texture);

            float cell = config.CellSize;
            Vector3 position = SlotMiddle(wallCell, wall, cell) - new Vector3(wall.x, 0f, wall.y) * (config.WallThickness * 0.5f + 0.005f);
            float rotation = YawFor(-wall);
            var board = new GameObject("Floor_Plan");
            board.transform.SetParent(BlockoutGeometry.Group(floor, "Floor_Plan"), false);
            board.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, rotation, 0f));

            Material frame = BlockoutGeometry.GetOrCreateLitMaterial(FloorPlanMaterialFolder, "FloorPlan_Frame", new Color(0.14f, 0.15f, 0.15f), 0.5f, 0.35f);
            float halfWidth = size.x * 0.5f + 0.05f;
            float bottom = PlanCentreHeight - size.y * 0.5f - 0.14f;
            float top = PlanCentreHeight + size.y * 0.5f + 0.2f;
            BlockoutGeometry.Box(board.transform, "Frame", new Vector3(-halfWidth, bottom, 0f), new Vector3(halfWidth, top, 0.025f), frame, false);

            var map = new GameObject("Map");
            map.transform.SetParent(board.transform, false);
            map.transform.localPosition = new Vector3(0f, PlanCentreHeight, 0.028f);
            map.transform.localScale = new Vector3(size.x, size.y, 1f);
            map.AddComponent<MeshFilter>().sharedMesh = FloorPlanQuad();
            var renderer = map.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            string title = $"{plan.Layout.FloorId}  {plan.Layout.DisplayName.ToUpperInvariant()}";
            AddLabel(board.transform, font, title, new Vector3(0f, PlanCentreHeight + size.y * 0.5f + 0.1f, 0.03f), new Vector2(size.x, 0.14f), StencilWhite);
            TextMeshPro legend = AddLabel(board.transform, font, "<color=#F2201A>RED DOT</color> YOU ARE HERE     <color=#D99E14>YELLOW</color> STAIRS",
                new Vector3(0f, PlanCentreHeight - size.y * 0.5f - 0.07f, 0.03f), new Vector2(size.x, 0.09f), StencilWhite);
            legend.fontStyle = FontStyles.Bold;
            AppendSignature(signature, floor, "Floor_Plan", position, rotation);
            links.FloorPlans++;
        }

        /// <summary>Where the player enters the floor: in front of a stair arrival that is not a sealed pocket, else outside the spawn exit.</summary>
        private static bool FindPlanAnchor(FloorPlan plan, RoomMap rooms, out Vector2Int here, out Vector2Int facing)
        {
            FloorGrid grid = plan.Grid;
            foreach (StairBlock block in plan.StairsArriving)
            {
                if (!FindEntry(grid, block, out Vector2Int inside, out Vector2Int outside))
                    continue;
                List<Vector2Int> room = RoomIdAt(grid, rooms, outside) >= 0 ? rooms.RoomOf(outside) : null;
                if (room == null || IsPocket(grid, room))
                    continue;
                here = outside;
                facing = outside - inside;
                return true;
            }
            foreach ((Vector2Int a, Vector2Int b) in ExitEdges(grid))
            {
                bool aInSpawn = plan.SpawnRoom.Contains(a);
                here = aInSpawn ? b : a;
                facing = here - (aInSpawn ? a : b);
                return true;
            }
            here = facing = default;
            return false;
        }

        /// <summary>A free solid wall for the plan: the nearest one to the entry, ahead of the entering player first, then to the sides.</summary>
        private static bool FindPlanWall(FloorGrid grid, RoomMap rooms, HashSet<(Vector2Int, Vector2Int)> usedSlots, Vector2Int here, Vector2Int facing, out Vector2Int cell, out Vector2Int wall)
        {
            var side = new Vector2Int(facing.y, -facing.x);
            return FindWallNear(grid, rooms, usedSlots, here, 0, new[] { facing, side, -side, -facing }, out cell, out wall);
        }

        /// <summary>Draws the floor's map turned so <paramref name="up"/> (a grid direction) points up; returns the board size in metres.</summary>
        private static Texture2D DrawFloorPlan(FloorPlan plan, Vector2Int here, Vector2Int up, out Vector2 size)
        {
            FloorGrid grid = plan.Grid;
            var right = new Vector2Int(up.y, -up.x);
            // Map extents along the reader's right and up, and where the grid corner nearest the bottom left is.
            Vector2Int[] corners = { Vector2Int.zero, new Vector2Int(grid.Width, 0), new Vector2Int(0, grid.Depth), new Vector2Int(grid.Width, grid.Depth) };
            int minRight = corners.Min(c => right.x * c.x + right.y * c.y);
            int minUp = corners.Min(c => up.x * c.x + up.y * c.y);
            int across = corners.Max(c => right.x * c.x + right.y * c.y) - minRight;
            int along = corners.Max(c => up.x * c.x + up.y * c.y) - minUp;
            int width = across * PlanPixelsPerCell + PlanMargin * 2;
            int height = along * PlanPixelsPerCell + PlanMargin * 2;
            size = new Vector2(width, height) / PlanPixelsPerCell * PlanMetresPerCell;

            var pixels = new Color[width * height];
            const float line = 0.11f;
            Vector2 hereCentre = new Vector2(here.x + 0.5f, here.y + 0.5f);
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++)
                {
                    float u = (i + 0.5f - PlanMargin) / PlanPixelsPerCell + minRight;
                    float v = (j + 0.5f - PlanMargin) / PlanPixelsPerCell + minUp;
                    // Grid point: right * u + up * v (right and up are unit grid axes).
                    var p = new Vector2(right.x * u + up.x * v, right.y * u + up.y * v);
                    pixels[j * width + i] = PlanPixel(grid, p, line, hereCentre);
                }
            }

            BlockoutGeometry.EnsureFolder(FloorPlanTextureFolder);
            string path = $"{FloorPlanTextureFolder}/FloorPlan_{plan.Layout.FloorId}.png";
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color PlanPixel(FloorGrid grid, Vector2 p, float line, Vector2 hereCentre)
        {
            if (p.x < 0f || p.y < 0f || p.x >= grid.Width || p.y >= grid.Depth)
                return PlanBackground;
            if ((p - hereCentre).sqrMagnitude < 0.4f * 0.4f)
                return (p - hereCentre).sqrMagnitude < 0.3f * 0.3f ? PlanHere : Color.white;

            int x = Mathf.FloorToInt(p.x), z = Mathf.FloorToInt(p.y);
            float fx = p.x - x, fz = p.y - z;
            char edge = FloorLayoutParser.Open;
            if (fx < line) edge = grid.EdgesAlongZ[x, z];
            else if (fx > 1f - line) edge = grid.EdgesAlongZ[x + 1, z];
            if (edge == FloorLayoutParser.Open)
            {
                if (fz < line) edge = grid.EdgesAlongX[x, z];
                else if (fz > 1f - line) edge = grid.EdgesAlongX[x, z + 1];
            }
            Color? edgeColour = PlanEdgeColour(edge);
            if (edgeColour.HasValue)
                return edgeColour.Value;

            char contents = grid.Cells[x, z];
            if (contents == FloorLayoutParser.Outside)
                return PlanBackground;
            if (contents == FloorLayoutParser.StairUp)
                return (Mathf.FloorToInt((p.x + p.y) * 4f) % 2 == 0) ? PlanStairs : PlanStairs * 0.75f;
            if (contents == FloorLayoutParser.StairArrival)
                return PlanArrival;
            return PlanFloor;
        }

        private static Color? PlanEdgeColour(char edge)
        {
            switch (edge)
            {
                case FloorLayoutParser.Open:
                case FloorLayoutParser.Door:
                case FloorLayoutParser.SpawnExit:
                    return null;
                case FloorLayoutParser.Window:
                    return PlanWindow;
                case FloorLayoutParser.StairGate:
                    return PlanStairs;
                case FloorLayoutParser.BarsClosed:
                case FloorLayoutParser.BarsOpen:
                    return PlanBars;
                default:
                    return PlanWall;
            }
        }

        private static Material FloorPlanMaterial(string floorId, Texture2D texture)
        {
            BlockoutGeometry.EnsureFolder(FloorPlanMaterialFolder);
            string path = $"{FloorPlanMaterialFolder}/FloorPlan_{floorId}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            // Unlit and a little dimmed: readable in the dark, without glowing.
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f, 1f));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A 1 x 1 m quad facing +Z whose texture reads correctly from the front (Unity's built-in quad faces -Z).</summary>
        private static Mesh FloorPlanQuad()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(FloorPlanQuadPath);
            if (mesh != null)
                return mesh;
            mesh = new Mesh { name = "FloorPlanQuad" };
            // Seen from +Z the reader's right is local -X, so u runs from +X to -X.
            mesh.vertices = new[] { new Vector3(0.5f, -0.5f, 0f), new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            mesh.triangles = new[] { 0, 3, 2, 0, 2, 1 };
            mesh.RecalculateBounds();
            BlockoutGeometry.EnsureFolder(Path.GetDirectoryName(FloorPlanQuadPath).Replace('\\', '/'));
            AssetDatabase.CreateAsset(mesh, FloorPlanQuadPath);
            return mesh;
        }
    }
}
