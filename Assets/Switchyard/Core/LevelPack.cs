using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Switchyard
{
    // An ordered, immutable set of puzzles. One bad board rejects the whole pack.
    public sealed class LevelPack
    {
        public const int Version = 1;
        const int FirstRevision = 1;

        [DataContract]
        sealed class Document
        {
            [DataMember(IsRequired = true)] public int version;
            [DataMember(IsRequired = true)] public string name;
            [DataMember(IsRequired = true)] public int revision;
            [DataMember(IsRequired = true)] public Entry[] levels;
        }

        [DataContract]
        sealed class Entry
        {
            [DataMember(IsRequired = true)] public string name;
            [DataMember(IsRequired = true)] public BoardJson.Level board;
        }

        readonly Dictionary<string, Board> boards = new Dictionary<string, Board>(StringComparer.Ordinal);

        public readonly string Name;
        public readonly int Revision;
        public readonly IReadOnlyList<string> LevelNames;
        public Board this[string level] { get { return boards[level]; } }

        // The list order is the order the player sees.
        public LevelPack(string name, int revision, IEnumerable<KeyValuePair<string, Board>> levels)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Missing pack name");
            }
            if (revision < FirstRevision)
            {
                throw new ArgumentException("Invalid pack revision " + revision);
            }
            if (levels == null)
            {
                throw new ArgumentNullException(nameof(levels));
            }
            var names = new List<string>();
            foreach (var level in levels)
            {
                if (string.IsNullOrWhiteSpace(level.Key))
                {
                    throw new ArgumentException("Missing level name");
                }
                if (level.Value == null)
                {
                    throw new ArgumentException("Missing board for level " + level.Key);
                }
                if (boards.ContainsKey(level.Key))
                {
                    throw new ArgumentException("Duplicate level " + level.Key);
                }
                boards.Add(level.Key, level.Value);
                names.Add(level.Key);
            }
            if (names.Count == 0)
            {
                throw new ArgumentException("Pack has no levels");
            }
            Name = name;
            Revision = revision;
            LevelNames = names.AsReadOnly();
        }

        public static LevelPack Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Empty pack");
            }
            var document = BoardJson.Parse<Document>(json, "pack");
            if (document == null || document.version != Version)
            {
                throw new ArgumentException("Unsupported pack version");
            }
            if (document.levels == null)
            {
                throw new ArgumentException("Pack has no levels");
            }
            var levels = new List<KeyValuePair<string, Board>>();
            foreach (var entry in document.levels)
            {
                if (entry == null)
                {
                    throw new ArgumentException("Missing level name");
                }
                levels.Add(new KeyValuePair<string, Board>(entry.name, ReadBoard(entry)));
            }
            return new LevelPack(document.name, document.revision, levels);
        }

        // Name the level so an author can find the broken board in a large pack.
        static Board ReadBoard(Entry entry)
        {
            try
            {
                return BoardJson.ToBoard(entry.board);
            }
            catch (ArgumentException error)
            {
                throw new ArgumentException("Level " + entry.name + ": " + error.Message, error);
            }
        }

        public static string Write(LevelPack pack)
        {
            if (pack == null)
            {
                throw new ArgumentNullException(nameof(pack));
            }
            var levels = new List<Entry>();
            foreach (var name in pack.LevelNames)
            {
                levels.Add(new Entry { name = name, board = BoardJson.ToLevel(pack[name]) });
            }
            return BoardJson.Format(new Document {
                version = Version, name = pack.Name, revision = pack.Revision, levels = levels.ToArray()
            });
        }
    }
}
