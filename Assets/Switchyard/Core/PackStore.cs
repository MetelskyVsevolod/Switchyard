using System;
using System.IO;
using System.Text;

namespace Switchyard
{
    // Keeps the installed level pack and the one before it in a folder owned by the game.
    // Every step is a file rename, so a crash leaves either the old pack or the new one.
    public sealed class PackStore
    {
        const string ActiveFile = "active.json";
        const string PreviousFile = "previous.json";
        const string StagedFile = "staged.json";
        const string PartialFile = "staged.partial";

        // Reject broken bytes instead of loading replacement characters into track IDs.
        static readonly Encoding strictUtf8 = new UTF8Encoding(false, true);

        readonly string folder;

        public LevelPack Active { get; private set; }
        public LevelPack Staged { get; private set; }

        // True when opening the store had to fall back to the previous pack.
        public bool Recovered { get; private set; }

        public PackStore(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                throw new ArgumentException("Missing pack folder");
            }
            this.folder = folder;
            Directory.CreateDirectory(folder);
            Active = Load(ActiveFile);
            Staged = Load(StagedFile);
            if (Active == null)
            {
                Recovered = RestorePrevious();
            }
        }

        // Validate and save an update without touching the pack in play.
        public void Stage(string json)
        {
            var pack = LevelPack.Read(json);
            RequireUpgrade(pack);
            var partial = PathOf(PartialFile);
            using (var file = new FileStream(partial, FileMode.Create, FileAccess.Write))
            {
                var bytes = strictUtf8.GetBytes(LevelPack.Write(pack));
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            Rename(PartialFile, StagedFile);
            Staged = pack;
        }

        public void Activate()
        {
            // Read the file again. It may have been damaged since it was staged.
            Staged = Load(StagedFile);
            if (Staged == null)
            {
                throw new InvalidOperationException("No valid staged pack");
            }
            RequireUpgrade(Staged);
            if (Active != null)
            {
                Rename(ActiveFile, PreviousFile);
            }
            Rename(StagedFile, ActiveFile);
            Active = Staged;
            Staged = null;
        }

        public void RollBack()
        {
            if (!RestorePrevious())
            {
                throw new InvalidOperationException("No valid previous pack");
            }
        }

        bool RestorePrevious()
        {
            var previous = Load(PreviousFile);
            if (previous == null)
            {
                return false;
            }
            Rename(PreviousFile, ActiveFile);
            Active = previous;
            return true;
        }

        void RequireUpgrade(LevelPack pack)
        {
            if (Active == null)
            {
                return;
            }
            if (pack.Name != Active.Name)
            {
                throw new ArgumentException("Expected pack " + Active.Name + " but got " + pack.Name);
            }
            if (pack.Revision <= Active.Revision)
            {
                throw new ArgumentException("Revision " + pack.Revision + " is not newer than " + Active.Revision);
            }
        }

        // Missing and damaged files both mean "no pack". Permission and disk errors still reach the caller.
        LevelPack Load(string file)
        {
            var path = PathOf(file);
            if (!File.Exists(path))
            {
                return null;
            }
            try
            {
                return LevelPack.Read(File.ReadAllText(path, strictUtf8));
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        void Rename(string from, string to)
        {
            if (File.Exists(PathOf(to)))
            {
                File.Replace(PathOf(from), PathOf(to), null);
            }
            else
            {
                File.Move(PathOf(from), PathOf(to));
            }
        }

        string PathOf(string file)
        {
            return Path.Combine(folder, file);
        }
    }
}
