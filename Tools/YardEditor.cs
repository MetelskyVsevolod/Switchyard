using System;
using System.IO;
using System.Text;
using Switchyard;

// Commands use whitespace-separated IDs. File commands take the entire remaining line.
static class YardEditor
{
    const string Help = "show | place ID X Y | link ID [FIRST [SECOND]] | remove ID | ends START GOAL\n" +
                        "check | run [DIVERTED ...] | save NEW_PATH | help | quit";

    static void Show(BoardDraft draft)
    {
        Console.WriteLine("{0}x{1}  {2} -> {3}", draft.Columns, draft.Rows, draft.Start, draft.Destination);
        foreach (var id in draft.TrackIds)
        {
            var p = draft.Position(id);
            var exits = draft.Exits(id);
            Console.WriteLine("({0},{1}) {2} -> {3}{4}", p.X, p.Y, id, exits.First ?? ".",
                              exits.Second == null ? "" : " / " + exits.Second);
        }
    }

    static void Save(BoardDraft draft, string path)
    {
        string json = draft.Export();
        var restored = BoardJson.Read(json);
        if (BoardJson.Write(restored) != json) throw new InvalidOperationException("Unstable JSON export");
        using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        using (var writer = new StreamWriter(file, new UTF8Encoding(false)))
            writer.WriteLine(json);
        Console.WriteLine("Saved " + path);
    }

    static void Execute(BoardDraft draft, string line)
    {
        var args = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        int n = args.Length;
        if (n == 0) return;
        string cmd = args[0];
        if (cmd == "show" && n == 1) Show(draft);
        else if (cmd == "place" && n == 4)
            draft.Place(args[1], int.Parse(args[2]), int.Parse(args[3]));
        else if (cmd == "link" && n >= 2 && n <= 4)
            draft.Connect(args[1], n > 2 ? args[2] : null, n > 3 ? args[3] : null);
        else if (cmd == "remove" && n == 2)
        {
            if (!draft.Remove(args[1])) throw new ArgumentException("Unknown track " + args[1]);
        }
        else if (cmd == "ends" && n == 3)
        {
            draft.Start = args[1];
            draft.Destination = args[2];
        }
        else if (cmd == "check" && n == 1)
        {
            draft.Build();
            Console.WriteLine("Valid board");
        }
        else if (cmd == "run")
        {
            var trip = new Dispatch(draft.Build().Yard, new ArraySegment<string>(args, 1, n - 1));
            Console.WriteLine("{0}  {1}", trip.Result, string.Join(" -> ", trip.Route));
        }
        else if (cmd == "save" && n >= 2) Save(draft, line.Substring(cmd.Length).Trim());
        else if (cmd == "help") Console.WriteLine(Help);
        else throw new ArgumentException("Unknown command or wrong argument count. Try help.");
    }

    static bool Recoverable(Exception e)
    {
        return e is ArgumentException || e is InvalidOperationException || e is IOException ||
               e is UnauthorizedAccessException || e is FormatException || e is OverflowException;
    }

    static int Main(string[] args)
    {
        // Track IDs may be Japanese. Keep them intact when the terminal locale is not UTF-8.
        var utf8 = new UTF8Encoding(false);
        Console.InputEncoding = utf8;
        Console.OutputEncoding = utf8;
        BoardDraft draft;
        try
        {
            if (args.Length == 1) draft = new BoardDraft(BoardJson.Read(File.ReadAllText(args[0])));
            else if (args.Length == 3 && args[0] == "--new")
                draft = new BoardDraft(int.Parse(args[1]), int.Parse(args[2]));
            else throw new ArgumentException("Usage: bash Tools/edit.sh LEVEL.json | --new COLUMNS ROWS");
        }
        catch (Exception e) when (Recoverable(e)) { Console.Error.WriteLine(e.Message); return 1; }

        Show(draft);
        Console.WriteLine(Help);
        bool failed = false;
        while (true)
        {
            if (!Console.IsInputRedirected) Console.Write("yard> ");
            string line = Console.ReadLine();
            if (line == null || line.Trim() == "quit") break;
            try { Execute(draft, line.Trim()); }
            catch (Exception e) when (Recoverable(e))
            {
                Console.Error.WriteLine(e.Message);
                failed = true;
            }
        }
        return failed && Console.IsInputRedirected ? 1 : 0;
    }
}
