using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace Switchyard
{
    // Only the transfer objects know about the file format. Board and Yard validate the graph.
    public static class BoardJson
    {
        public const int Version = 1;

        [DataContract]
        internal sealed class Level
        {
            [DataMember(IsRequired = true)] public int version;
            [DataMember(IsRequired = true)] public int columns;
            [DataMember(IsRequired = true)] public int rows;
            [DataMember(IsRequired = true)] public string start;
            [DataMember(IsRequired = true)] public string destination;
            [DataMember(IsRequired = true)] public Node[] tracks;
        }

        [DataContract]
        internal sealed class Node
        {
            [DataMember(IsRequired = true)] public string id;
            [DataMember(IsRequired = true)] public int x;
            [DataMember(IsRequired = true)] public int y;
            [DataMember(EmitDefaultValue = false)] public string first;
            [DataMember(EmitDefaultValue = false)] public string second;
        }

        public static Board Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Empty level");
            return ToBoard(Parse<Level>(json, "level"));
        }

        internal static T Parse<T>(string json, string kind) where T : class
        {
            try
            {
                using (var input = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(input);
                }
            }
            catch (Exception error) when (IsFormatError(error))
            {
                throw new ArgumentException("Invalid " + kind + " JSON or missing required field", error);
            }
        }

        // Mono reports damage inside a nested object as a wrapped XML error, not a SerializationException.
        static bool IsFormatError(Exception error)
        {
            return error is SerializationException ||
                   (error is TargetInvocationException && error.InnerException != null &&
                    (error.InnerException is XmlException || IsFormatError(error.InnerException)));
        }

        internal static string Format<T>(T value) where T : class
        {
            using (var output = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(T)).WriteObject(output, value);
                return Encoding.UTF8.GetString(output.ToArray());
            }
        }

        internal static Board ToBoard(Level level)
        {
            if (level == null || level.version != Version) throw new ArgumentException("Unsupported level version");
            if (level.tracks == null) throw new ArgumentException("Missing tracks");

            var tracks = new Dictionary<string, Yard.Track>(StringComparer.Ordinal);
            var cells = new Dictionary<string, Board.Cell>(StringComparer.Ordinal);
            foreach (var node in level.tracks)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id))
                    throw new ArgumentException("Missing track ID");
                if (tracks.ContainsKey(node.id)) throw new ArgumentException("Duplicate track " + node.id);
                tracks.Add(node.id, new Yard.Track(node.first, node.second));
                cells.Add(node.id, new Board.Cell(node.x, node.y));
            }
            var yard = new Yard(level.start, level.destination, tracks);
            return new Board(yard, level.columns, level.rows, cells);
        }

        public static string Write(Board board)
        {
            return Format(ToLevel(board));
        }

        internal static Level ToLevel(Board board)
        {
            if (board == null) throw new ArgumentNullException(nameof(board));
            var ids = new List<string>(board.Yard.TrackIds);
            ids.Sort(StringComparer.Ordinal);
            var nodes = new List<Node>();
            foreach (var id in ids)
            {
                var track = board.Yard[id];
                nodes.Add(new Node { id = id, x = board[id].X, y = board[id].Y,
                                     first = track.First, second = track.Second });
            }
            return new Level {
                version = Version, columns = board.Columns, rows = board.Rows,
                start = board.Yard.Start, destination = board.Yard.Destination, tracks = nodes.ToArray()
            };
        }
    }
}
