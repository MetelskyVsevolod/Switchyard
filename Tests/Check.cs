using System;
using System.Collections.Generic;
using Switchyard;

partial class Check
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

    static void CheckTrain()
    {
        var run = new TrainRun(Board.Harbor());
        run.Advance(10);
        Assert(run.X == 1 && run.Y == 2 && run.Result == null && !run.Retry(), "Waiting at crane");
        Assert(run.Depart() && !run.Depart() && !run.TryToggle(4, 2) && !run.Retry(), "Locked trip");
        run.Advance(1.5);
        Assert(run.X == 4 && run.Y == 2 && run.Duration > 4, "Pass fork at track speed");
        run.Advance(1);
        Assert(run.X > 4 && run.X < 9 && run.Y < 2 && run.Y > 1 && run.Result == null, "Shed curve");
        run.Advance(100);
        Assert(run.Result == Outcome.WrongTerminal && run.X == 9 && run.Y == 1, "Wrong stop");
        Assert(!run.TryToggle(4, 2) && run.Retry() && run.X == 1 && run.Result == null, "Return to planning");
        Assert(run.TryToggle(4, 2) && run.Depart(), "Retry to pier");
        for (int i = 0; i < 150; i++) run.Advance(1.0 / 60);
        var other = new TrainRun(Board.Harbor());
        other.TryToggle(4, 2);
        other.Depart();
        other.Advance(2.5);
        Assert(Math.Abs(run.X - other.X) < 1e-9 && Math.Abs(run.Y - other.Y) < 1e-9 &&
               run.Y > 2, "Frame independent pier curve");
        run.Advance(100);
        Assert(run.Result == Outcome.Delivered && run.X == 9 && run.Y == 3, "Delivery");
        Assert(run.Retry() && run.Preview.Result == Outcome.Delivered, "Retain switch on replay");
        var yard = new Yard("a", "b", new Dictionary<string, Yard.Track> {
            { "a", new Yard.Track("a", "b") }, { "b", new Yard.Track() }
        });
        var loop = new TrainRun(new Board(yard, 2, 1, new Dictionary<string, Board.Cell> {
            { "a", new Board.Cell(0, 0) }, { "b", new Board.Cell(1, 0) }
        }));
        Assert(loop.Depart() && loop.Result == Outcome.Loop && loop.Retry(), "Zero-length loop");
    }

    static void RejectJson(string json, string reason)
    {
        try { BoardJson.Read(json); }
        catch (ArgumentException e) { Assert(e.Message.Contains(reason), e.Message); return; }
        throw new Exception("Expected rejection for " + reason);
    }

    static void CheckJson()
    {
        const string json = @"{""version"":1,""columns"":2,""rows"":1,""start"":""港"",""destination"":""駅"",
            ""tracks"":[{""id"":""港"",""x"":0,""y"":0,""first"":""駅""},{""id"":""駅"",""x"":1,""y"":0}]}";
        var saved = BoardJson.Write(BoardJson.Read(json));
        var copy = BoardJson.Read(saved);
        Assert(copy.TrackAt(0, 0) == "港" && copy.Yard["港"].First == "駅", "Unicode level");
        Assert(BoardJson.Write(copy) == saved, "Stable export");
        RejectJson(json.Replace("\"version\":1", "\"version\":2"), "Unsupported");
        RejectJson(json.Replace("\"x\":0,", ""), "required");
        RejectJson(json.Replace("\"id\":\"駅\"", "\"id\":\"港\""), "Duplicate track");
        RejectJson(json.Replace("\"first\":\"駅\"", "\"first\":\"海\""), "missing track");
        RejectJson(json.Replace("\"x\":1", "\"x\":0"), "Overlapping");
        RejectJson(json.Substring(0, 24), "Invalid level");
        RejectJson(json.Replace("\"x\":1", "\"x\":99999999999"), "Invalid level");
        RejectJson(json.Replace("\"x\":1", "\"x\":\"east\""), "Invalid level");
        // A download can stop anywhere. Every cut before the track list closes must be reported.
        var complete = saved.LastIndexOf(']') + 1;
        for (var length = 1; length < complete; length++)
        {
            RejectJson(saved.Substring(0, length), "Invalid level");
        }
    }

    static void CheckLevel(string name, int switches, string winningRoute, int expectedLoops)
    {
        var json = System.IO.File.ReadAllText("Assets/Switchyard/Levels/" + name + ".json");
        var board = BoardJson.Read(json);
        var exported = BoardJson.Write(board);
        Assert(BoardJson.Write(BoardJson.Read(exported)) == exported, name + " round trip");
        if (name == "harbor")
            Assert(exported == BoardJson.Write(Board.Harbor()), "Tutorial matches built-in board");

        var choices = new List<string>();
        foreach (var id in board.Yard.TrackIds)
            if (board.Yard.IsSwitch(id)) choices.Add(id);
        Assert(choices.Count == switches, name + " switch count");
        int wins = 0, loops = 0;
        for (int mask = 0; mask < (1 << switches); mask++)
        {
            var run = new TrainRun(board);
            for (int i = 0; i < switches; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                var cell = board[choices[i]];
                Assert(run.TryToggle(cell.X, cell.Y), name + " toggle " + choices[i]);
            }
            Assert(run.Depart() && run.Duration > 0 && run.Duration < 30, name + " finite trip");
            run.Advance(run.Duration);
            Assert(run.Phase == RunPhase.Arrived && run.Result == run.Preview.Result, name + " arrival");
            if (run.Result == Outcome.Loop) loops++;
            if (run.Result != Outcome.Delivered) continue;
            wins++;
            var goal = board[board.Yard.Destination];
            Assert(run.X == goal.X && run.Y == goal.Y, name + " destination");
            Assert(string.Join("/", run.Preview.Route) == winningRoute, name + " winning stops");
        }
        Assert(wins == 1 && loops == expectedLoops, name + " outcome counts");
    }

    static void CheckDraft()
    {
        var source = Board.Harbor();
        var draft = new BoardDraft(source);
        draft.Place("fork", 1, 2);
        draft.Remove("shed");
        draft.Remove("pier");
        var errors = draft.Diagnose();
        Assert(errors.Contains("Overlapping tracks crane and fork") &&
               errors.Contains("Invalid destination pier") &&
               errors.Contains("fork.first points to missing track shed") &&
               errors.Contains("fork.second points to missing track pier"), "All broken inbound links");
        bool blocked = false;
        try { draft.Export(); }
        catch (InvalidOperationException) { blocked = true; }
        Assert(blocked && source.TrackAt(4, 2) == "fork" && source.Yard["fork"].First == "shed",
               "Broken draft cannot replace original");
        draft.Place("fork", 5, 2);
        draft.Place("pier", 9, 3);
        draft.Connect("fork", "crane", "pier");
        var preview = draft.Build();
        draft.Connect("fork", "crane");
        Assert(draft.Diagnose().Contains("Unreachable destination pier"), "Disconnected cycle");
        Assert(new Dispatch(preview.Yard, new[] { "fork" }).Result == Outcome.Delivered,
               "Preview isolated from later edits");
        draft.Connect("fork", "pier", "pier");
        draft.Place("pier", 11, 3);
        errors = draft.Diagnose();
        Assert(errors.Contains("Invalid switch at fork") && errors.Contains("Outside board at pier"),
               "Invalid switch and bounds");
        var fresh = new BoardDraft(4, 2) { Start = "港", Destination = "駅" };
        fresh.Place("港", 0, 0);
        fresh.Place("駅", 3, 1);
        fresh.Connect("港", "駅");
        var imported = new BoardDraft(BoardJson.Read(fresh.Export()));
        Assert(imported.Export() == fresh.Export() && imported.Position("駅").Y == 1, "Draft round trip");
        imported.Connect("駅", "港");
        Assert(imported.Diagnose().Contains("Destination must be a terminal: 駅"), "Goal has an exit");
        foreach (string name in new[] { "harbor", "freight", "breakwater" })
        {
            var board = BoardJson.Read(System.IO.File.ReadAllText("Assets/Switchyard/Levels/" + name + ".json"));
            Assert(new BoardDraft(board).Export() == BoardJson.Write(board), name + " draft parity");
        }
    }

    static void Main()
    {
        CheckLevel("harbor", 1, "crane/fork/pier", 0);
        CheckLevel("freight", 2, "depot/west/east/ferry", 0);
        CheckLevel("breakwater", 3, "dock/inlet/lock/spit/beacon", 1);
        CheckDraft();
        CheckJson();
        CheckPack();
        CheckStore();
        CheckBoard();
        CheckTrain();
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
