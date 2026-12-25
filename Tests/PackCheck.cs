using System;
using System.Collections.Generic;
using System.IO;
using Switchyard;

partial class Check
{
    static readonly string[] shippedLevels = { "harbor", "freight", "breakwater" };

    static KeyValuePair<string, Board> Level(string name, Board board)
    {
        return new KeyValuePair<string, Board>(name, board);
    }

    static LevelPack ShippedPack(int revision)
    {
        var levels = new List<KeyValuePair<string, Board>>();
        foreach (var name in shippedLevels)
        {
            var json = File.ReadAllText("Assets/Switchyard/Levels/" + name + ".json");
            levels.Add(Level(name, BoardJson.Read(json)));
        }
        return new LevelPack("港めぐり", revision, levels);
    }

    static void RejectPack(Action build, string reason)
    {
        try
        {
            build();
        }
        catch (ArgumentException e)
        {
            Assert(e.Message.Contains(reason), "Expected '" + reason + "' but got '" + e.Message + "'");
            return;
        }
        throw new Exception("Expected pack rejection for " + reason);
    }

    static void RejectPackJson(string json, string from, string to, string reason)
    {
        Assert(json.Contains(from), "Fixture contains " + from);
        RejectPack(() => LevelPack.Read(json.Replace(from, to)), reason);
    }

    static void CheckPack()
    {
        const int revision = 7;
        var json = LevelPack.Write(ShippedPack(revision));
        var pack = LevelPack.Read(json);
        Assert(pack.Name == "港めぐり" && pack.Revision == revision, "Pack identity");
        Assert(string.Join("/", pack.LevelNames) == string.Join("/", shippedLevels), "Player order, not sorted");
        Assert(LevelPack.Write(pack) == json, "Stable pack export");
        foreach (var name in shippedLevels)
        {
            var file = File.ReadAllText("Assets/Switchyard/Levels/" + name + ".json");
            Assert(BoardJson.Write(pack[name]) == BoardJson.Write(BoardJson.Read(file)), name + " unchanged in pack");
        }

        RejectPackJson(json, "\"revision\":7", "\"revision\":0", "Invalid pack revision 0");
        RejectPackJson(json, "\"name\":\"港めぐり\"", "\"name\":\" \"", "Missing pack name");
        RejectPackJson(json, "\"name\":\"freight\"", "\"name\":\"harbor\"", "Duplicate level harbor");
        RejectPackJson(json, "\"name\":\"freight\"", "\"name\":\"\"", "Missing level name");
        RejectPackJson(json, "\"revision\":7,", "", "required field");
        // Only the last board has a beacon, so this also proves later levels are validated.
        RejectPackJson(json, "\"id\":\"beacon\"", "\"id\":\"lamp\"", "Level breakwater: ");
        RejectPack(() => LevelPack.Read("{\"version\":2,\"name\":\"a\",\"revision\":1,\"levels\":[]}"), "Unsupported pack");
        RejectPack(() => LevelPack.Read("{\"version\":1,\"name\":\"a\",\"revision\":1,\"levels\":[]}"), "no levels");
        RejectPack(() => LevelPack.Read("{\"version\":1,\"name\":\"a\",\"revision\":1,\"levels\":[null]}"), "Missing level");
        RejectPack(() => LevelPack.Read(json.Substring(0, json.Length / 2)), "Invalid pack JSON");
        RejectPack(() => LevelPack.Read(" "), "Empty pack");
        RejectPack(() => new LevelPack("a", revision, new[] { Level("empty", null) }), "Missing board for level empty");
    }
}
