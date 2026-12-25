using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Switchyard;

static class PackBuilder
{
    const string Usage = "Usage: bash Tools/pack.sh build NAME REVISION NEW_PACK.json LEVEL.json...\n" +
                         "       bash Tools/pack.sh check PACK.json";
    const int CheckArguments = 2;
    const int FirstLevelArgument = 4;

    static void Show(LevelPack pack)
    {
        Console.WriteLine("{0}  revision {1}", pack.Name, pack.Revision);
        foreach (var name in pack.LevelNames)
        {
            var board = pack[name];
            var tracks = 0;
            var switches = 0;
            foreach (var id in board.Yard.TrackIds)
            {
                tracks++;
                if (board.Yard.IsSwitch(id))
                {
                    switches++;
                }
            }
            Console.WriteLine("{0}  {1}x{2}  {3} tracks  {4} switches  {5} -> {6}", name, board.Columns, board.Rows,
                              tracks, switches, board.Yard.Start, board.Yard.Destination);
        }
    }

    // File names become level names, in the order given.
    static LevelPack Build(string name, string revision, IEnumerable<string> paths)
    {
        var levels = new List<KeyValuePair<string, Board>>();
        foreach (var path in paths)
        {
            try
            {
                var board = BoardJson.Read(File.ReadAllText(path));
                levels.Add(new KeyValuePair<string, Board>(Path.GetFileNameWithoutExtension(path), board));
            }
            catch (ArgumentException error)
            {
                throw new ArgumentException(path + ": " + error.Message, error);
            }
        }
        return new LevelPack(name, int.Parse(revision), levels);
    }

    static void Save(LevelPack pack, string path)
    {
        var json = LevelPack.Write(pack);
        using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
        {
            using (var writer = new StreamWriter(file, new UTF8Encoding(false)))
            {
                writer.WriteLine(json);
            }
        }
    }

    static void Run(string[] args)
    {
        if (args.Length == CheckArguments && args[0] == "check")
        {
            Show(LevelPack.Read(File.ReadAllText(args[1])));
        }
        else if (args.Length > FirstLevelArgument && args[0] == "build")
        {
            var paths = new ArraySegment<string>(args, FirstLevelArgument, args.Length - FirstLevelArgument);
            var pack = Build(args[1], args[2], paths);
            Save(pack, args[3]);
            Show(pack);
        }
        else
        {
            throw new ArgumentException(Usage);
        }
    }

    static int Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        try
        {
            Run(args);
            return 0;
        }
        catch (Exception e) when (e is ArgumentException || e is IOException || e is FormatException ||
                                  e is OverflowException || e is UnauthorizedAccessException)
        {
            Console.Error.WriteLine(e.Message);
            return 1;
        }
    }
}
