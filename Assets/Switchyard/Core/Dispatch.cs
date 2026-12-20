using System;
using System.Collections.Generic;

namespace Switchyard
{
    public enum Outcome { Delivered, WrongTerminal, Loop }

    public sealed class Dispatch
    {
        public readonly Outcome Result;
        public readonly IReadOnlyList<string> Route;

        // Switches are locked on departure. The same layout and choices always replay identically.
        public Dispatch(Yard yard, IEnumerable<string> diverted)
        {
            if (yard == null) throw new ArgumentNullException(nameof(yard));
            var selected = new HashSet<string>(diverted, StringComparer.Ordinal);
            foreach (var key in selected)
                if (!yard.IsSwitch(key)) throw new ArgumentException("Unknown switch " + key);

            var visited = new HashSet<string>();
            var route = new List<string>();
            var id = yard.Start;
            while (true)
            {
                route.Add(id);
                if (!visited.Add(id)) { Result = Outcome.Loop; break; }
                var track = yard[id];
                if (track.First == null)
                {
                    Result = id == yard.Destination ? Outcome.Delivered : Outcome.WrongTerminal;
                    break;
                }
                id = selected.Contains(id) ? track.Second : track.First;
            }
            Route = route.AsReadOnly();
        }
    }
}
