using System;
using System.Collections.Generic;

namespace Switchyard
{
    // Grid coordinates start at the upper left. Renderers choose the pixel scale.
    public sealed class Board
    {
        public struct Cell
        {
            public readonly int X, Y;
            public Cell(int x, int y) { X = x; Y = y; }
        }

        public readonly Yard Yard;
        public readonly int Columns, Rows;
        private readonly Dictionary<string, Cell> cells;
        private readonly Dictionary<Cell, string> occupants = new Dictionary<Cell, string>();
        public Cell this[string id] { get { return cells[id]; } }

        public Board(Yard yard, int columns, int rows, IDictionary<string, Cell> positions)
        {
            if (yard == null) throw new ArgumentNullException(nameof(yard));
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            Yard = yard;
            Columns = columns;
            Rows = rows;
            cells = new Dictionary<string, Cell>(positions, StringComparer.Ordinal);
            foreach (var id in yard.TrackIds)
            {
                Cell cell;
                if (!cells.TryGetValue(id, out cell))
                    throw new ArgumentException("Missing position for " + id);
                if (cell.X < 0 || cell.X >= columns || cell.Y < 0 || cell.Y >= rows)
                    throw new ArgumentException("Outside board at " + id);
                string other;
                if (occupants.TryGetValue(cell, out other))
                    throw new ArgumentException("Overlapping tracks " + other + " and " + id);
                occupants.Add(cell, id);
            }
            if (cells.Count != occupants.Count)
                throw new ArgumentException("Position supplied for unknown track");
        }

        public string TrackAt(int x, int y)
        {
            string id;
            return occupants.TryGetValue(new Cell(x, y), out id) ? id : null;
        }

        public static Board Harbor()
        {
            var yard = new Yard("crane", "pier", new Dictionary<string, Yard.Track> {
                { "crane", new Yard.Track("fork") },
                { "fork", new Yard.Track("shed", "pier") },
                { "shed", new Yard.Track() },
                { "pier", new Yard.Track() }
            });
            return new Board(yard, 11, 5, new Dictionary<string, Cell> {
                { "crane", new Cell(1, 2) }, { "fork", new Cell(4, 2) },
                { "shed", new Cell(9, 1) }, { "pier", new Cell(9, 3) }
            });
        }
    }
}
