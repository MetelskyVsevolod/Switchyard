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
        Console.WriteLine(checks + " checks passed");
    }
}
