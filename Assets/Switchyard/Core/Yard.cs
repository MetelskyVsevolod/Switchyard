using System;
using System.Collections.Generic;

namespace Switchyard
{
    // Each entry is a station, a fixed track or a two-way switch.
    public sealed class Yard
    {
        public sealed class Track
        {
            public readonly string First, Second;
            public Track(string first = null, string second = null)
            {
                First = first;
                Second = second;
            }
        }

        private readonly Dictionary<string, Track> tracks;
        public readonly string Start, Destination;
        public IEnumerable<string> TrackIds { get { return tracks.Keys; } }
        public Track this[string id] { get { return tracks[id]; } }

        public bool IsSwitch(string id)
        {
            return id != null && tracks.ContainsKey(id) && tracks[id].Second != null;
        }

        public Yard(string start, string destination, IDictionary<string, Track> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            tracks = new Dictionary<string, Track>(source, StringComparer.Ordinal);
            Start = start;
            Destination = destination;
            if (string.IsNullOrWhiteSpace(start) || !tracks.ContainsKey(start))
                throw new ArgumentException("Missing departure track");
            if (string.IsNullOrWhiteSpace(destination) || !tracks.ContainsKey(destination) || start == destination)
                throw new ArgumentException("Invalid destination");

            foreach (var pair in tracks)
            {
                var t = pair.Value;
                if (string.IsNullOrWhiteSpace(pair.Key) || t == null)
                    throw new ArgumentException("Empty track ID or definition");
                if (t.Second != null && (t.First == null || t.First == t.Second))
                    throw new ArgumentException("Invalid switch at " + pair.Key);
                foreach (var exit in new[] { t.First, t.Second })
                    if (exit != null && !tracks.ContainsKey(exit))
                        throw new ArgumentException(pair.Key + " points to missing track " + exit);
            }
            if (tracks[destination].First != null)
                throw new ArgumentException("Destination must be a terminal");
            var seen = new HashSet<string>();
            var queue = new Queue<string>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var id = queue.Dequeue();
                if (!seen.Add(id)) continue;
                var track = tracks[id];
                if (track.First != null) queue.Enqueue(track.First);
                if (track.Second != null) queue.Enqueue(track.Second);
            }
            if (!seen.Contains(destination)) throw new ArgumentException("Unreachable destination " + destination);
        }
    }
}
