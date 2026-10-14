using System.Collections.Generic;

namespace BreakOut08.Editor
{
    /// <summary>
    /// Contents of one floor layout. Cells are indexed [x, z] with z = 0 at the south (bottom of the text).
    /// </summary>
    internal sealed class FloorGrid
    {
        public FloorGrid(int width, int depth)
        {
            Width = width;
            Depth = depth;
            Cells = new char[width, depth];
            EdgesAlongX = new char[width, depth + 1];
            EdgesAlongZ = new char[width + 1, depth];
        }

        public int Width { get; }
        public int Depth { get; }

        /// <summary>Cell contents, [x, z].</summary>
        public char[,] Cells { get; }

        /// <summary>Edge on the line z = zLine between cells (x, zLine - 1) and (x, zLine), [x, zLine].</summary>
        public char[,] EdgesAlongX { get; }

        /// <summary>Edge on the line x = xLine between cells (xLine - 1, z) and (xLine, z), [xLine, z].</summary>
        public char[,] EdgesAlongZ { get; }

        /// <summary>Room types from "@room x z type" lines: a cell of the room and the type name, with the line number.</summary>
        public List<(UnityEngine.Vector2Int cell, string type, int line)> RoomTypes { get; } = new List<(UnityEngine.Vector2Int, string, int)>();

        public char Cell(int x, int z)
        {
            return x >= 0 && x < Width && z >= 0 && z < Depth ? Cells[x, z] : FloorLayoutParser.Outside;
        }

        public bool IsInside(int x, int z)
        {
            return Cell(x, z) != FloorLayoutParser.Outside;
        }
    }

    /// <summary>
    /// Reads floor layout text. Every grid cell (BuildingConfig cell size) is one character, and the walls
    /// between cells are the characters in between, so a layout of W x D cells is (2W + 1) columns by
    /// (2D + 1) lines. The top line is the north side. Lines starting with // are comments.
    ///
    ///   +#+#+#+      Example (3 x 2 cells).
    ///   #P RE.#
    ///   + + +B+      Cell characters (odd column, odd line):
    ///   #. .#.#        ' ' nothing   '.' floor   'P' player spawn   'R' weapon-selection area   'K' wall-clock spot
    ///   +#+#+#+        'U' stair up (2 x 2)   'V' stair arriving from below (2 x 2)   'L' ceiling lamp (floodlight outdoors)
    ///                  'T' watchtower (2 x 2)   'C' cover block   'H' covered cell (roofed, outdoor floors)   'X' helipad centre
    ///                Edge characters (between cells):
    ///                  ' ' open   '#' wall   'D' doorway   'E' spawn-room exit (timer start)
    ///                  'W' window   'B' cell bars   'O' open cell bars   'G' stair gate (entrance of every 'U')   'R' railing
    ///                  'A' parapet (low roof-edge wall)
    ///                On outdoor layouts '#' is a yard wall and 'D' a yard gateway.
    ///                Corner characters (even column, even line) are ignored; '+' is the convention.
    ///
    /// Lines starting with @ are directives, outside the grid (Phase 12):
    ///   @room x z type   the room containing cell (x, z) is furnished as that type (e.g. "@room 12 4 armoury");
    ///                    anything after // on the line is a comment.
    /// </summary>
    internal static class FloorLayoutParser
    {
        public const char Outside = ' ';
        public const char Floor = '.';
        public const char Spawn = 'P';
        public const char WeaponArea = 'R';
        public const char Clock = 'K';
        public const char StairUp = 'U';
        public const char StairArrival = 'V';
        public const char Lamp = 'L';
        public const char Tower = 'T';
        public const char Cover = 'C';
        public const char Covered = 'H';
        public const char Helipad = 'X';

        public const char Open = ' ';
        public const char Wall = '#';
        public const char Door = 'D';
        public const char SpawnExit = 'E';
        public const char Window = 'W';
        public const char BarsClosed = 'B';
        public const char BarsOpen = 'O';
        public const char StairGate = 'G';
        public const char Railing = 'R';
        public const char Parapet = 'A';

        private const string CellCharacters = " .PRKUVLTCHX";
        private const string EdgeCharacters = " #DEWBOGRA";
        private const string CommentPrefix = "//";
        private const string DirectivePrefix = "@";

        public static bool IsDoor(char edge)
        {
            return edge == Door || edge == SpawnExit || edge == StairGate;
        }

        /// <summary>Parses layout text. Returns null and adds to <paramref name="errors"/> if it is invalid.</summary>
        public static FloorGrid Parse(string text, string source, List<string> errors)
        {
            var lines = new List<string>();
            var lineNumbers = new List<int>();
            var directives = new List<(string text, int line)>();
            string[] rawLines = text.Replace("\r", "").Split('\n');
            for (int i = 0; i < rawLines.Length; i++)
            {
                if (rawLines[i].TrimStart().StartsWith(CommentPrefix))
                    continue;
                if (rawLines[i].TrimStart().StartsWith(DirectivePrefix))
                {
                    directives.Add((rawLines[i].Trim(), i + 1));
                    continue;
                }
                lines.Add(rawLines[i]);
                lineNumbers.Add(i + 1);
            }

            // Blank lines before and after the grid are ignored.
            while (lines.Count > 0 && lines[lines.Count - 1].Trim().Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
                lineNumbers.RemoveAt(lineNumbers.Count - 1);
            }
            while (lines.Count > 0 && lines[0].Trim().Length == 0)
            {
                lines.RemoveAt(0);
                lineNumbers.RemoveAt(0);
            }

            if (lines.Count < 3 || lines.Count % 2 == 0)
            {
                errors.Add($"{source}: the grid needs an odd number of lines (2 x rows + 1) and at least 3; found {lines.Count}.");
                return null;
            }

            int columns = 0;
            foreach (string line in lines)
                columns = System.Math.Max(columns, line.Length);
            if (columns % 2 == 0)
                columns++;
            if (columns < 3)
            {
                errors.Add($"{source}: the grid needs at least 3 columns.");
                return null;
            }

            int depth = (lines.Count - 1) / 2;
            var grid = new FloorGrid((columns - 1) / 2, depth);
            int errorCountBefore = errors.Count;

            for (int row = 0; row < lines.Count; row++)
            {
                string line = lines[row].PadRight(columns);
                bool cellRow = row % 2 == 1;
                for (int column = 0; column < columns; column++)
                {
                    bool cellColumn = column % 2 == 1;
                    if (!cellRow && !cellColumn)
                        continue;

                    char character = line[column];
                    string kind = cellRow && cellColumn ? "cell" : "edge";
                    string allowed = cellRow && cellColumn ? CellCharacters : EdgeCharacters;
                    if (allowed.IndexOf(character) < 0)
                    {
                        errors.Add($"{source} line {lineNumbers[row]}, column {column + 1}: '{character}' is not a valid {kind} character.");
                        continue;
                    }

                    if (cellRow && cellColumn)
                        grid.Cells[(column - 1) / 2, depth - 1 - (row - 1) / 2] = character;
                    else if (cellRow)
                        grid.EdgesAlongZ[column / 2, depth - 1 - (row - 1) / 2] = character;
                    else
                        grid.EdgesAlongX[(column - 1) / 2, depth - row / 2] = character;
                }
            }

            foreach ((string directive, int line) in directives)
            {
                int comment = directive.IndexOf(CommentPrefix, System.StringComparison.Ordinal);
                string content = comment >= 0 ? directive.Substring(0, comment) : directive;
                string[] parts = content.Substring(1).Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 4 && parts[0] == "room" && int.TryParse(parts[1], out int x) && int.TryParse(parts[2], out int z))
                    grid.RoomTypes.Add((new UnityEngine.Vector2Int(x, z), parts[3].ToLowerInvariant(), line));
                else
                    errors.Add($"{source} line {line}: '{directive}' is not a valid directive; expected '@room x z type'.");
            }

            return errors.Count == errorCountBefore ? grid : null;
        }
    }
}
