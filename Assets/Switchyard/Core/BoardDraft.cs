using System;
using System.Collections.Generic;

namespace Switchyard
{
    // A draft can contain unfinished links. Only validated snapshots enter gameplay.
    public sealed class BoardDraft
    {
        readonly SortedDictionary<string, Yard.Track> tracks =
            new SortedDictionary<string, Yard.Track>(StringComparer.Ordinal);
        readonly Dictionary<string, Board.Cell> cells =
            new Dictionary<string, Board.Cell>(StringComparer.Ordinal);

        public readonly int Columns, Rows;
        public string Start { get; set; }
        public string Destination { get; set; }
        public IEnumerable<string> TrackIds => tracks.Keys;
        public Board.Cell Position(string id) => cells[id];
        public Yard.Track Exits(string id) => tracks[id];

        public BoardDraft(int columns, int rows)
        {
            if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));
            if (rows <= 0) throw new ArgumentOutOfRangeException(nameof(rows));
            Columns = columns;
            Rows = rows;
        }

        public BoardDraft(Board source) : this(
            (source ?? throw new ArgumentNullException(nameof(source))).Columns, source.Rows)
        {
            Start = source.Yard.Start;
            Destination = source.Yard.Destination;
            foreach (var id in source.Yard.TrackIds)
            {
                tracks.Add(id, source.Yard[id]);
                cells.Add(id, source[id]);
            }
        }

        // Moving a track preserves its links. Allow temporary overlap while swapping cells.
        public void Place(string id, int x, int y)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing track ID");
            if (!tracks.ContainsKey(id)) tracks.Add(id, new Yard.Track());
            cells[id] = new Board.Cell(x, y);
        }

        public void Connect(string id, string first = null, string second = null)
        {
            if (!tracks.ContainsKey(id)) throw new ArgumentException("Unknown track " + id);
            tracks[id] = new Yard.Track(first, second);
        }

        // Keep inbound references so the author can see and repair each affected switch.
        public bool Remove(string id)
        {
            cells.Remove(id);
            return tracks.Remove(id);
        }

        public List<string> Diagnose()
        {
            var errors = new List<string>();
            bool hasStart = Start != null && tracks.ContainsKey(Start);
            bool hasGoal = Destination != null && tracks.ContainsKey(Destination);
            if (!hasStart) errors.Add("Missing departure track " + Start);
            if (!hasGoal || Destination == Start) errors.Add("Invalid destination " + Destination);
            if (hasGoal && tracks[Destination].First != null)
                errors.Add("Destination must be a terminal: " + Destination);

            var occupied = new Dictionary<Board.Cell, string>();
            foreach (var pair in tracks)
            {
                string id = pair.Key;
                var cell = cells[id];
                if (cell.X < 0 || cell.X >= Columns || cell.Y < 0 || cell.Y >= Rows)
                    errors.Add("Outside board at " + id);
                if (occupied.TryGetValue(cell, out string other))
                    errors.Add("Overlapping tracks " + other + " and " + id);
                else occupied.Add(cell, id);

                var t = pair.Value;
                if (t.Second != null && (t.First == null || t.First == t.Second))
                    errors.Add("Invalid switch at " + id);
                if (t.First != null && !tracks.ContainsKey(t.First))
                    errors.Add(id + ".first points to missing track " + t.First);
                if (t.Second != null && !tracks.ContainsKey(t.Second))
                    errors.Add(id + ".second points to missing track " + t.Second);
            }
            if (hasStart && hasGoal)
            {
                var seen = new HashSet<string>();
                var todo = new Stack<string>();
                todo.Push(Start);
                while (todo.Count > 0)
                {
                    var id = todo.Pop();
                    if (!seen.Add(id) || !tracks.TryGetValue(id, out Yard.Track t)) continue;
                    if (t.First != null) todo.Push(t.First);
                    if (t.Second != null) todo.Push(t.Second);
                }
                if (!seen.Contains(Destination)) errors.Add("Unreachable destination " + Destination);
            }
            return errors;
        }

        public Board Build()
        {
            var errors = Diagnose();
            if (errors.Count != 0) throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            return new Board(new Yard(Start, Destination, tracks), Columns, Rows, cells);
        }

        public string Export() => BoardJson.Write(Build());
    }
}
