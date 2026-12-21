using System;
using Switchyard;

// Export the tutorial topology for GitHub without requiring the Unity editor.
static class BoardPreview
{
    static int X(Board.Cell c) { return 40 + c.X * 80; }
    static int Y(Board.Cell c) { return 32 + c.Y * 64; }

    static void Main()
    {
        var board = Board.Harbor();
        Console.WriteLine("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 {0} {1}'>",
                          board.Columns * 80, board.Rows * 64);
        Console.WriteLine("<title>Crane to pier / クレーンから埠頭へ</title>");
        Console.WriteLine("<rect width='100%' height='100%' rx='16' fill='#102d39'/>");
        var normal = new Dispatch(board.Yard, new string[0]);
        var active = new System.Collections.Generic.HashSet<string>(normal.Route);
        for (int row = 0; row < board.Rows; row++)
        for (int col = 0; col < board.Columns; col++)
        {
            var id = board.TrackAt(col, row);
            if (id == null) continue;
            var a = board[id];
            foreach (var next in new[] { board.Yard[id].First, board.Yard[id].Second })
            {
                if (next == null) continue;
                var b = board[next];
                var path = string.Format("M{0} {1} C{2} {1} {2} {3} {4} {3}",
                                         X(a), Y(a), (X(a) + X(b)) / 2, Y(b), X(b));
                bool selected = active.Contains(id) && next == board.Yard[id].First;
                Console.WriteLine("<path d='{0}' fill='none' stroke='{1}' stroke-width='13'/>",
                                  path, selected ? "#ffbf59" : "#8eb7bc");
                Console.WriteLine("<path d='{0}' fill='none' stroke='#102d39' stroke-width='6'/>", path);
            }
        }
        foreach (var id in new[] { "crane", "fork", "shed", "pier" })
        {
            var p = board[id];
            string label = id == "crane" ? "Crane / クレーン" : id == "fork" ? "Switch / 分岐器" :
                           id == "shed" ? "Shed / 車庫" : "Pier / 埠頭";
            Console.WriteLine("<circle cx='{0}' cy='{1}' r='14' fill='#102d39' stroke='{2}' stroke-width='6'/>",
                              X(p), Y(p), id == board.Yard.Destination ? "#5de0bc" : "#ffbf59");
            Console.WriteLine("<text x='{0}' y='{1}' text-anchor='middle' font-family='sans-serif' font-size='18' fill='#f6f1dc'>{2}</text>",
                              X(p), Y(p) + (p.Y == 1 ? -30 : 46), label);
        }
        Console.WriteLine("</svg>");
    }
}
