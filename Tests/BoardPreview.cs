using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Switchyard;

// Render the bundled boards from the same cells and links that Dispatch traverses.
static class BoardPreview
{
    static int X(Board.Cell c) { return 40 + c.X * 80; }
    static int Y(Board.Cell c) { return 32 + c.Y * 64; }

    static readonly Dictionary<string, string> Labels = new Dictionary<string, string> {
        {"crane","Crane / クレーン"}, {"fork","Switch / 分岐器"}, {"shed","Shed / 車庫"}, {"pier","Pier / 埠頭"},
        {"depot","Depot / 車両基地"}, {"west","West / 西"}, {"east","East / 東"}, {"mill","Mill / 工場"},
        {"silo","Silo / サイロ"}, {"ferry","Ferry / フェリー"}, {"dock","Dock / ドック"},
        {"inlet","Inlet / 入江"}, {"boatyard","Yard / 造船所"}, {"lock","Lock / 水門"},
        {"quay","Quay / 岸壁"}, {"spit","Spit / 砂州"}, {"return","Return / 戻り線"}, {"beacon","Beacon / 灯台"}
    };

    static Board Load(string name)
    {
        return BoardJson.Read(File.ReadAllText("Assets/Switchyard/Levels/" + name + ".json"));
    }

    static string Render(string name, Board board, Dispatch route)
    {
        var rails = new StringBuilder();
        var stops = new StringBuilder();
        var active = new HashSet<string>(RailIds(route).Split(' '));
        foreach (var id in board.Yard.TrackIds)
        {
            var a = board[id];
            foreach (var next in new[] { board.Yard[id].First, board.Yard[id].Second })
            {
                if (next == null) continue;
                var b = board[next];
                string path = string.Format("M{0} {1} C{2} {1} {2} {3} {4} {3}",
                    X(a), Y(a), (X(a) + X(b)) / 2, Y(b), X(b));
                bool selected = active.Contains("rail-" + id + "-" + next);
                rails.AppendFormat("<g id='rail-{0}-{1}' color='{2}'>\n", id, next, selected ? "#ffc345" : "#9badad");
                rails.AppendFormat("<path d='{0}' stroke='#8b806a' stroke-width='25'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='#55473e' stroke-width='24' stroke-dasharray='5 7'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='#233843' stroke-width='17'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='currentColor' stroke-width='12'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='#37424a' stroke-width='6'/></g>\n", path);
            }

            string label = Labels[id];
            stops.AppendFormat("<g id='stop-{0}' transform='translate({1} {2})'>\n", id, X(a), Y(a));
            if (id != board.Yard.Start)
                stops.AppendFormat("<circle r='16' fill='#132e3a' stroke='{0}' stroke-width='5'/>\n",
                    id == board.Yard.Destination ? "#42edb4" : "#fff0cb");
            if (board.Yard.IsSwitch(id))
            {
                int direction = Math.Sign(board[board.Yard[id].First].Y - a.Y);
                stops.Append("<path d='M-9 0H0L9 " + (direction * 7) + "' stroke='#ffc345' stroke-width='4' fill='none'/>\n");
            }
            // Offset signs away from the breakwater return track.
            int shift = id == "inlet" ? -14 : id == "spit" ? 14 : id == "boatyard" ? 30 : 0;
            if (shift != 0) stops.AppendFormat("<g transform='translate({0} 0)'>", shift);
            stops.Append("<rect x='-69' y='25' width='138' height='31' rx='6' fill='#132e3a'/>\n");
            stops.AppendFormat("<text y='46' text-anchor='middle' font-family='sans-serif' font-weight='bold' font-size='15' fill='#fff3d6'>{0}</text>", label);
            if (shift != 0) stops.Append("</g>");
            stops.Append("</g>\n");
        }
        var start = board[board.Yard.Start];
        string title = name == "harbor" ? "Crane to pier / クレーンから埠頭へ" :
                       name == "freight" ? "Freight / 貨物線" : "Breakwater / 防波堤";
        return File.ReadAllText("Tools/Harbor.svg")
            .Replace("BOARD_TITLE", title)
            .Replace("<!-- shore -->", File.ReadAllText("Tools/" + name + "-shore.svgpart").TrimEnd())
            .Replace("WAREHOUSE", name == "breakwater" ? "642 253" : "650 5")
            .Replace("VESSEL", name == "harbor" ? "664 345" : "170 333")
            .Replace("<!-- rails -->", rails.ToString())
            .Replace("START_CELL", X(start) + " " + Y(start))
            .Replace("<!-- stops -->", stops.ToString());
    }

    static string RailIds(Dispatch preview)
    {
        var ids = new List<string>();
        for (int i = 1; i < preview.Route.Count; i++)
            ids.Add("rail-" + preview.Route[i - 1] + "-" + preview.Route[i]);
        return string.Join(" ", ids);
    }

    // Export evenly timed positions so the offline demo plays the tested simulation.
    static string Trip(TrainRun run)
    {
        run.Depart();
        double duration = run.Duration;
        int steps = Math.Max(1, (int)Math.Ceiling(duration * 12));
        var points = new List<string>();
        for (int i = 0; i <= steps; i++)
        {
            if (i > 0) run.Advance(i == steps ? duration : duration / steps);
            points.Add(FormattableString.Invariant($"[{40 + run.X * 80:0.##},{32 + run.Y * 64:0.##}]"));
        }
        return FormattableString.Invariant($"{{duration:{duration * 1000:0},result:'{run.Result}',points:[{string.Join(",", points)}]}}");
    }

    // Precompute only the small, bundled puzzles. No level parser or solver runs in the browser.
    static string Puzzle(string key, Board board)
    {
        var ids = new List<string>();
        var switches = new List<string>();
        foreach (var id in board.Yard.TrackIds)
        {
            if (!board.Yard.IsSwitch(id)) continue;
            ids.Add(id);
            var track = board.Yard[id];
            switches.Add($"{{id:'{id}',exits:['{track.First}','{track.Second}']}}");
        }
        if (ids.Count > 8) throw new InvalidOperationException("Too many preview combinations");
        var trips = new List<string>();
        for (int mask = 0; mask < (1 << ids.Count); mask++)
        {
            var run = new TrainRun(board);
            for (int i = 0; i < ids.Count; i++)
            {
                var cell = board[ids[i]];
                if ((mask & (1 << i)) != 0) run.TryToggle(cell.X, cell.Y);
            }
            var route = run.Preview.Route;
            // Dispatch stops at the first repeated node. Omit the approach from the loop.
            int repeat = route.Count - 1;
            if (run.Preview.Result == Outcome.Loop)
                repeat = new List<string>(route).IndexOf(route[route.Count - 1]);
            var cycle = new List<string>();
            if (repeat < route.Count - 1)
                for (int i = repeat; i < route.Count; i++) cycle.Add(route[i]);
            trips.Add($"{{stops:'{string.Join(" ", route)}',cycle:'{string.Join(" ", cycle)}',rails:'{RailIds(run.Preview)}',end:'{route[route.Count - 1]}',trip:{Trip(run)}}}");
        }
        return "{key:'" + key + "',goal:'" + board.Yard.Destination + "',switches:[" + string.Join(",", switches) +
               "],routes:[\n" + string.Join(",\n", trips) + "]}";
    }

    static void Main(string[] args)
    {
        // Mono follows the terminal locale and would otherwise replace Japanese labels with "?".
        Console.OutputEncoding = new UTF8Encoding(false);
        string name = args.Length == 0 ? "harbor" : args[0];
        var names = new[] { "harbor", "freight", "breakwater" };
        // Independent reference for persisted trips, bypassing TrainRun and the HTML table.
        if (args.Length == 1 && name == "--dispatch")
        {
            foreach (var key in names)
            {
                var yard = Load(key).Yard;
                var ids = new List<string>(yard.TrackIds).FindAll(yard.IsSwitch);
                if (ids.Count > 8) throw new InvalidOperationException("Too many switch combinations");
                for (int mask = 0; mask < (1 << ids.Count); mask++)
                {
                    var diverted = new List<string>();
                    for (int i = 0; i < ids.Count; i++)
                        if ((mask & (1 << i)) != 0) diverted.Add(ids[i]);
                    var trip = new Dispatch(yard, diverted);
                    Console.WriteLine("{0}\t{1}\t{2}\t{3}\t{4}", key, mask,
                        string.Join(" ", ids), string.Join(" ", trip.Route), trip.Result);
                }
            }
            return;
        }
        if (args.Length > 1 || (name != "--interactive" && Array.IndexOf(names, name) < 0))
            throw new ArgumentException("Usage: Tests/preview.sh [harbor|freight|breakwater|--interactive|--dispatch]");
        var templates = new StringBuilder();
        var puzzles = new List<string>();
        foreach (var key in names)
        {
            if (name != "--interactive" && key != name) continue;
            var board = Load(key);
            var svg = Render(key, board, new TrainRun(board).Preview);
            if (name == key) { Console.Write(svg); return; }
            templates.AppendLine("<template>" + svg.TrimEnd() + "</template>");
            puzzles.Add(Puzzle(key, board));
        }
        Console.Write(File.ReadAllText("Tools/Preview.html")
            .Replace("<!-- boards -->", templates.ToString().TrimEnd())
            .Replace("PUZZLES", string.Join(",\n", puzzles)));
    }
}
