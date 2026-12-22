using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Switchyard;

// Render the tutorial from the same cells and links that Dispatch traverses.
static class BoardPreview
{
    static int X(Board.Cell c) { return 40 + c.X * 80; }
    static int Y(Board.Cell c) { return 32 + c.Y * 64; }

    static string Render(Board board, Dispatch route)
    {
        var rails = new StringBuilder();
        var stops = new StringBuilder();
        var active = new HashSet<string>(route.Route);
        foreach (var id in new[] { "crane", "fork", "shed", "pier" })
        {
            var a = board[id];
            foreach (var next in new[] { board.Yard[id].First, board.Yard[id].Second })
            {
                if (next == null) continue;
                var b = board[next];
                string path = string.Format("M{0} {1} C{2} {1} {2} {3} {4} {3}",
                    X(a), Y(a), (X(a) + X(b)) / 2, Y(b), X(b));
                bool selected = active.Contains(id) && active.Contains(next);
                rails.AppendFormat("<g id='rail-{0}-{1}' color='{2}'>\n", id, next, selected ? "#ffc345" : "#9badad");
                rails.AppendFormat("<path d='{0}' stroke='#8b806a' stroke-width='25'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='#55473e' stroke-width='24' stroke-dasharray='5 7'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='#233843' stroke-width='17'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='currentColor' stroke-width='12'/>\n", path);
                rails.AppendFormat("<path d='{0}' stroke='#37424a' stroke-width='6'/></g>\n", path);
            }

            string label = id == "crane" ? "Crane / クレーン" : id == "fork" ? "Switch / 分岐器" :
                           id == "shed" ? "Shed / 車庫" : "Pier / 埠頭";
            stops.AppendFormat("<g id='stop-{0}' transform='translate({1} {2})'>\n", id, X(a), Y(a));
            if (id != board.Yard.Start)
                stops.AppendFormat("<circle r='16' fill='#132e3a' stroke='{0}' stroke-width='5'/>\n",
                    id == board.Yard.Destination ? "#42edb4" : "#fff0cb");
            if (board.Yard.IsSwitch(id))
                stops.Append("<path d='M-9 0H0L9 -7' stroke='#ffc345' stroke-width='4' fill='none'/>\n");
            stops.Append("<rect x='-69' y='25' width='138' height='31' rx='6' fill='#132e3a'/>\n");
            stops.AppendFormat("<text y='46' text-anchor='middle' font-family='sans-serif' font-weight='bold' font-size='15' fill='#fff3d6'>{0}</text></g>\n", label);
        }
        var start = board[board.Yard.Start];
        return File.ReadAllText("Tools/Harbor.svg").Replace("<!-- rails -->", rails.ToString())
            .Replace("START_CELL", X(start) + " " + Y(start))
            .Replace("<!-- stops -->", stops.ToString());
    }

    static void Main()
    {
        var board = Board.Harbor();
        Console.Write(Render(board, new Dispatch(board.Yard, new string[0])));
    }
}
