using System;
using System.IO;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    public enum LoadResult { Nothing, Ok, FromBackup, Damaged, Newer }

    /// <summary>
    /// One profile on the disk. A new save first goes to a file of its own, so losing power never costs more than the last step.
    /// Files that cannot be read are never deleted, only put aside.
    /// </summary>
    public static class SaveFile
    {
        const string Name = "postup.json", Backup = "postup.zaloha.json", Fresh = "postup.novy.json";

        /// <summary>Null = nothing is read or written, for measurements.</summary>
        public static string Folder { get; set; } = Default;

        /// <summary>In the Editor away from the progress of the real game.</summary>
        public static string Default => Application.isEditor ? "Temp/Save" : Application.persistentDataPath;

        static string At(string name) => Path.Combine(Folder, name);

        public static LoadResult Load(out SaveData data)
        {
            data = null;
            if (Folder == null) return LoadResult.Nothing;
            var main = Read(Name, out data);
            if (main is LoadResult.Ok or LoadResult.Newer) return main;
            if (Read(Backup, out data) == LoadResult.Ok) return LoadResult.FromBackup;
            data = null;
            return main;
        }

        static LoadResult Read(string name, out SaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(At(name))) return LoadResult.Nothing;
                data = SaveData.Parse(File.ReadAllText(At(name)));
            }
            catch (Exception e) when (IsDisk(e))
            {
                return LoadResult.Damaged;
            }
            if (data == null) return LoadResult.Damaged;
            return data.Version > SaveData.Current ? LoadResult.Newer : LoadResult.Ok;
        }

        /// <returns>False when the disk refuses; the game goes on.</returns>
        public static bool Save(SaveData data)
        {
            if (Folder == null) return true;
            try
            {
                Directory.CreateDirectory(Folder);
                var old = Read(Name, out _);
                PutAside(Name, old);
                PutAside(Backup, Read(Backup, out _));
                File.WriteAllText(At(Fresh), data.ToJson());
                if (old == LoadResult.Ok) File.Replace(At(Fresh), At(Name), At(Backup));
                else File.Move(At(Fresh), At(Name));
                return true;
            }
            catch (Exception e) when (IsDisk(e))
            {
                return false;
            }
        }

        static void PutAside(string name, LoadResult state)
        {
            if (state is LoadResult.Damaged or LoadResult.Newer) File.Move(At(name), At($"postup.odlozeny-{Guid.NewGuid():N}.json"));
        }

        static bool IsDisk(Exception e) => e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException;
    }
}
