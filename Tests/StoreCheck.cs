using System;
using System.IO;
using System.Text;
using Switchyard;

partial class Check
{
    const int OldRevision = 1;
    const int NewRevision = 2;
    const int NextRevision = 3;

    static void Blocked(Action action, string reason)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException e)
        {
            Assert(e.Message.Contains(reason), reason);
            return;
        }
        throw new Exception("Expected to be blocked: " + reason);
    }

    static string PackJson(int revision)
    {
        return LevelPack.Write(ShippedPack(revision));
    }

    // Each scenario gets its own folder with the old pack installed.
    static void WithStore(Action<string, PackStore> scenario)
    {
        var folder = Path.Combine(Path.GetTempPath(), "switchyard-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new PackStore(folder);
            Assert(store.Active == null && store.Staged == null && !store.Recovered, "Empty store");
            store.Stage(PackJson(OldRevision));
            store.Activate();
            scenario(folder, store);
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    static void CheckInstalled(string folder, int revision, bool recovered, string label)
    {
        var store = new PackStore(folder);
        Assert(store.Active != null && store.Active.Revision == revision, label + " revision");
        Assert(LevelPack.Write(store.Active) == PackJson(revision), label + " levels");
        Assert(store.Recovered == recovered, label + " recovery flag");
        Assert(!new PackStore(folder).Recovered, label + " stays repaired");
    }

    static void CheckStore()
    {
        WithStore((folder, store) =>
        {
            store.Stage(PackJson(NewRevision));
            Assert(store.Active.Revision == OldRevision, "Staging leaves the active pack in play");
            var reopened = new PackStore(folder);
            Assert(reopened.Active.Revision == OldRevision && reopened.Staged.Revision == NewRevision,
                   "Staged pack survives a restart");
            reopened.Activate();
            Assert(reopened.Active.Revision == NewRevision && reopened.Staged == null, "Activate update");
            CheckInstalled(folder, NewRevision, false, "Updated");
            reopened.RollBack();
            CheckInstalled(folder, OldRevision, false, "Rolled back");
            Blocked(reopened.RollBack, "No valid previous pack");
            Assert(reopened.Active.Revision == OldRevision, "Failed rollback keeps the active pack");
            reopened.Stage(PackJson(NewRevision));
            reopened.Activate();
            CheckInstalled(folder, NewRevision, false, "Installed again after rollback");
        });

        WithStore((folder, store) =>
        {
            store.Stage(PackJson(NewRevision));
            RejectPack(() => store.Stage(PackJson(NextRevision).Replace("\"id\":\"beacon\"", "\"id\":\"lamp\"")),
                       "Level breakwater: ");
            RejectPack(() => store.Stage(PackJson(OldRevision)), "not newer");
            RejectPack(() => store.Stage(PackJson(NextRevision).Replace("港めぐり", "別のパック")), "Expected pack");
            Assert(store.Staged.Revision == NewRevision && new PackStore(folder).Staged.Revision == NewRevision,
                   "Rejected updates keep the earlier staged pack");
            File.WriteAllText(Path.Combine(folder, "staged.json"), PackJson(NewRevision).Substring(1));
            Blocked(store.Activate, "No valid staged pack");
            CheckInstalled(folder, OldRevision, false, "Damaged after staging");
        });

        // Stop between the two renames in Activate.
        WithStore((folder, store) =>
        {
            store.Stage(PackJson(NewRevision));
            File.Move(Path.Combine(folder, "active.json"), Path.Combine(folder, "previous.json"));
            CheckInstalled(folder, OldRevision, true, "Interrupted activation");
            var retry = new PackStore(folder);
            retry.Activate();
            CheckInstalled(folder, NewRevision, false, "Retried activation");
        });

        WithStore((folder, store) =>
        {
            store.Stage(PackJson(NewRevision));
            store.Activate();
            var active = Path.Combine(folder, "active.json");
            // Damage a level name. The JSON still parses, but 0xFF never appears in UTF-8.
            var latin1 = Encoding.GetEncoding("iso-8859-1");
            var text = File.ReadAllText(active, latin1);
            Assert(text.Contains("\"name\":\"harbor\""), "Level name to damage");
            File.WriteAllText(active, text.Replace("\"name\":\"harbor\"", "\"name\":\"\u00ffarbor\""), latin1);
            CheckInstalled(folder, OldRevision, true, "Damaged active pack");
        });

        WithStore((folder, store) =>
        {
            File.WriteAllText(Path.Combine(folder, "active.json"), "");
            File.WriteAllText(Path.Combine(folder, "staged.partial"), "{\"version\":");
            var broken = new PackStore(folder);
            Assert(broken.Active == null && !broken.Recovered, "Nothing left to recover");
            broken.Stage(PackJson(OldRevision));
            broken.Activate();
            CheckInstalled(folder, OldRevision, false, "Reinstalled over damage");
        });
    }
}
