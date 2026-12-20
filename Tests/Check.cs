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

    static void Main()
    {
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
