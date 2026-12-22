using System;
using System.Collections.Generic;
using Switchyard;

class Check
{
    static int checks;
    static void Assert(bool ok, string label)
    {
        if (!ok) throw new Exception(label);
        checks++;
    }

    static void Reject(Dictionary<string, Yard.Track> tracks, string reason)
    {
        try { new Yard("crane", "pier", tracks); }
        catch (ArgumentException e) { Assert(e.Message.Contains(reason), reason); return; }
        throw new Exception("Accepted invalid level");
    }

    static void RejectLayout(Yard yard, Dictionary<string, Board.Cell> cells, string reason)
    {
        try { new Board(yard, 11, 5, cells); }
        catch (ArgumentException e) { Assert(e.Message.Contains(reason), reason); return; }
        throw new Exception("Accepted invalid layout");
    }

    static void CheckBoard()
    {
        var board = Board.Harbor();
        var positions = new Dictionary<string, Board.Cell>();
        foreach (var id in board.Yard.TrackIds)
        {
            positions.Add(id, board[id]);
            Assert(board.TrackAt(board[id].X, board[id].Y) == id, "Cell lookup " + id);
        }
        Assert(board.TrackAt(0, 0) == null && board.TrackAt(-1, 2) == null, "Blank space");
        var route = new Dispatch(board.Yard, new[] { board.TrackAt(4, 2) });
        Assert(route.Result == Outcome.Delivered, "Select pier branch by cell");
        var snapshot = new Board(board.Yard, 11, 5, positions);
        positions["pier"] = board["shed"];
        Assert(snapshot["pier"].Y == 3, "Layout changed after editing input");
        RejectLayout(board.Yard, positions, "Overlapping");
        positions["pier"] = new Board.Cell(11, 4);
        RejectLayout(board.Yard, positions, "Outside");
        positions.Remove("pier");
        RejectLayout(board.Yard, positions, "Missing position");
        positions.Add("pier", board["pier"]);
        positions.Add("ghost", new Board.Cell(0, 0));
        RejectLayout(board.Yard, positions, "unknown track");
    }

    static void Main()
    {
        CheckBoard();
        var plan = new RoutePlan(Board.Harbor());
        var initial = plan.Preview;
        Assert(!plan.TryToggle(-1, 2) && !plan.TryToggle(0, 0), "Ignore empty cells");
        Assert(!plan.TryToggle(9, 3) && !plan.TryToggle(1, 2), "Ignore fixed track");
        Assert(initial == plan.Preview, "Invalid input preserves preview");
        Assert(plan.TryToggle(4, 2) && plan.Preview.Result == Outcome.Delivered, "Divert to pier");
        Assert(initial.Result == Outcome.WrongTerminal && initial.Route[2] == "shed", "Preserve original route");
        Assert(plan.TryToggle(4, 2) && plan.Preview.Route[2] == "shed", "Restore default");
        var tracks = new Dictionary<string, Yard.Track> {
            { "crane", new Yard.Track("fork") }, { "fork", new Yard.Track("shed", "pier") },
            { "shed", new Yard.Track() }, { "pier", new Yard.Track() }
        };
        var yard = new Yard("crane", "pier", tracks);
        tracks["fork"] = new Yard.Track("broken");
        Assert(yard["fork"].Second == "pier", "Snapshot changed");
        Reject(tracks, "missing track broken");
        tracks["fork"] = new Yard.Track("crane");
        Reject(tracks, "Unreachable");
        tracks["fork"] = new Yard.Track("pier", "pier");
        Reject(tracks, "Invalid switch");
        var direct = new Dispatch(yard, new string[0]);
        Assert(direct.Result == Outcome.WrongTerminal, "Wrong terminal");
        var choice = new[] { "fork" };
        var delivered = new Dispatch(yard, choice);
        Assert(delivered.Result == Outcome.Delivered, "Delivery");
        Assert(string.Join("/", delivered.Route) == "crane/fork/pier", "Replay route");
        tracks["fork"] = new Yard.Track("crane", "pier");
        var loop = new Dispatch(new Yard("crane", "pier", tracks), new string[0]);
        Assert(loop.Result == Outcome.Loop && loop.Route.Count == 3, "Loop detection");
        bool rejected = false;
        try { new Dispatch(yard, new[] { "shed" }); }
        catch (ArgumentException) { rejected = true; }
        Assert(rejected, "Non-switch command");
        Console.WriteLine(checks + " checks passed");
    }
}
