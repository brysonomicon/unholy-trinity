using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace UnholyTrinity.Hex.Editing
{
    /// <summary>Edit-mode preview of a MapManager's definition, drawn with Handles so no GameObjects are spawned.</summary>
    static class HexMapGizmos
    {
        private static readonly Vector3[] Corners = new Vector3[7];

        private static readonly Color SpawnColor = new Color(0.2f, 1f, 0.4f);
        private static readonly Color InvalidSpawnColor = Color.red;

        private static HexTileStyle _defaultStyle;

        private static HexTileStyle DefaultStyle => _defaultStyle != null ? _defaultStyle : _defaultStyle = HexTileStyle.CreateDefault();

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Selected | GizmoType.Pickable)]
        private static void Draw(MapManager manager, GizmoType gizmoType)
        {
            // In play mode the spawned meshes already show the map.
            if (Application.isPlaying || manager.Definition == null)
                return;

            var layout = manager.Layout;
            var style = DefaultStyle;

            var previousZTest = Handles.zTest;
            Handles.zTest = CompareFunction.LessEqual;
            try
            {
                foreach (var entry in manager.Definition.Entries)
                {
                    var tile = entry.ToTile();
                    DrawTile(layout, tile, style.ColorFor(tile));
                }
                foreach (var entry in manager.Definition.Entries)
                {
                    if (entry.Type != TileType.Portal)
                        continue;
                    if (entry.Portal.ExitOnly)
                    {
                        OutlineHex(layout, entry.Coord, style.PortalColor, 5f);
                        Handles.Label(layout.HexToWorld(entry.Coord), "EXIT", EditorStyles.whiteBoldLabel);
                        continue;
                    }

                    bool twoWay = manager.Definition.TryGetTile(entry.Portal.Target, out var target)
                                  && target.Type == TileType.Portal && target.Portal.IsEntrance
                                  && target.Portal.Target == entry.Coord;
                    DrawPortalLink(layout, entry.Coord, entry.Portal.Target, style.PortalColor, !twoWay);
                    if (entry.Portal.RotationSteps % 6 != 0)
                        Handles.Label(layout.HexToWorld(entry.Coord), $"R{entry.Portal.RotationSteps}", EditorStyles.whiteBoldLabel);
                }

                DrawSpawnPoints(layout, manager.Definition);
            }
            finally
            {
                Handles.zTest = previousZTest;
            }
        }

        public static void DrawTile(HexLayout layout, HexTile tile, Color color)
        {
            var center = layout.HexToWorld(tile.Coord);
            FillHex(layout, center, 0.92f, color, tile.Type == TileType.Wall ? 0.9f : 0.55f);

            switch (tile.Type)
            {
                case TileType.Boost:
                    if (tile.Boost.Mode == BoostMode.Fixed)
                        DrawArrow(layout, center, tile.Boost.Direction, Color.white);
                    Handles.Label(center, tile.Boost.Strength.ToString("+0;-0;0"), EditorStyles.whiteBoldLabel);
                    break;

                case TileType.Wall:
                    DrawWallLabel(center, tile.WallSettings);
                    break;

                case TileType.PickupPoint:
                    Handles.Label(center, tile.Pickup.HasPickup ? tile.Pickup.Pickup.name : "P?", EditorStyles.boldLabel);
                    break;

                case TileType.Health:
                    var label = tile.Health.Lethal ? "KILL" : $"H{tile.Health.Amount:+0;-0;0}";
                    if (tile.Health.Trigger == HealthTrigger.OnStop)
                        label += " stop";
                    Handles.Label(center, label, EditorStyles.whiteBoldLabel);
                    break;
            }
        }

        // outline and facing arrow per spawn point. P1 and P2 are the starts, S3 onwards are
        // respawn-only, numbered in list order. red when the point isn't on a walkable tile
        private static void DrawSpawnPoints(HexLayout layout, HexMapDefinition definition)
        {
            for (int i = 0; i < definition.SpawnPoints.Count; i++)
            {
                var spawnPoint = definition.SpawnPoints[i];
                bool walkable = definition.TryGetTile(spawnPoint.Coord, out var tile) && tile.IsWalkable;
                var color = walkable ? SpawnColor : InvalidSpawnColor;
                var center = layout.HexToWorld(spawnPoint.Coord);
                var label = i < 2 ? $"P{i + 1}" : $"S{i + 1}";

                OutlineHex(layout, spawnPoint.Coord, color, 5f);
                DrawArrow(layout, center, spawnPoint.Facing, color);
                Handles.Label(center, label, EditorStyles.whiteBoldLabel);
            }
        }

        private static void DrawWallLabel(Vector3 center, WallSettings wall)
        {
            switch (wall.Kind)
            {
                case WallKind.Bouncy:
                    Handles.Label(center, "B", EditorStyles.whiteBoldLabel);
                    break;

                case WallKind.Spiked:
                    var scaled = wall.DamageMode == SpikeDamageMode.ScaledBySpeed ? "×v" : "";
                    Handles.Label(center, $"S{wall.Damage}{scaled}", EditorStyles.whiteBoldLabel);
                    break;
            }
        }

        private static void FillHex(HexLayout layout, Vector3 center, float scale, Color color, float alpha)
        {
            for (int i = 0; i < 6; i++)
                Corners[i] = center + layout.CornerOffset(i) * scale;
            Corners[6] = Corners[0];

            var fill = color;
            fill.a = alpha;
            Handles.color = Color.white;
            Handles.DrawSolidRectangleWithOutline(new[] { Corners[0], Corners[1], Corners[2], Corners[3] }, fill, Color.clear);
            Handles.DrawSolidRectangleWithOutline(new[] { Corners[3], Corners[4], Corners[5], Corners[0] }, fill, Color.clear);
            Handles.color = new Color(0f, 0f, 0f, 0.6f);
            Handles.DrawPolyLine(Corners);
        }

        public static void OutlineHex(HexLayout layout, HexCoord coord, Color color, float thickness = 3f)
        {
            var center = layout.HexToWorld(coord);
            for (int i = 0; i < 6; i++)
                Corners[i] = center + layout.CornerOffset(i);
            Corners[6] = Corners[0];
            Handles.color = color;
            Handles.DrawAAPolyLine(thickness, Corners);
        }

        public static void DrawArrow(HexLayout layout, Vector3 center, HexDirection direction, Color color)
        {
            var dir = layout.DirectionToWorld(direction);
            var side = Vector3.Cross(Vector3.up, dir) * (layout.Size * 0.25f);
            var tip = center + dir * (layout.Size * 0.6f);
            var tail = center - dir * (layout.Size * 0.4f);
            Handles.color = color;
            Handles.DrawAAPolyLine(4f, tail, tip);
            Handles.DrawAAPolyLine(4f, tip - dir * (layout.Size * 0.3f) + side, tip, tip - dir * (layout.Size * 0.3f) - side);
        }

        // two-way pairs draw once per side, so a plain dotted line; one-way links get an arrowhead at the target
        private static void DrawPortalLink(HexLayout layout, HexCoord from, HexCoord to, Color color, bool oneWay)
        {
            var a = layout.HexToWorld(from) + Vector3.up * 0.05f;
            var b = layout.HexToWorld(to) + Vector3.up * 0.05f;
            Handles.color = color;
            Handles.DrawDottedLine(a, b, 4f);
            if (!oneWay || (b - a).sqrMagnitude < 0.0001f)
                return;

            var dir = (b - a).normalized;
            var tip = b - dir * (layout.Size * 0.6f);
            var side = Vector3.Cross(Vector3.up, dir) * (layout.Size * 0.25f);
            var back = tip - dir * (layout.Size * 0.35f);
            Handles.DrawAAPolyLine(4f, back + side, tip, back - side);
        }
    }
}
