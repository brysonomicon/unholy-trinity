using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace UnholyTrinity.Replays
{
    public static class ReplayStorage
    {
        private const string Extension = ".json";

        private const int MaxFiles = 30;

        public static string Folder => Path.Combine(Application.persistentDataPath, "Replays");

        public static string NewFilePath(string mapId)
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            return Path.Combine(Folder, $"{stamp}_{mapId}{Extension}");
        }

        public static void Save(MatchRecord record, string path)
        {
            Directory.CreateDirectory(Folder);

            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonUtility.ToJson(record, true));

            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }
        }

        public static MatchRecord Load(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                MatchRecord record = JsonUtility.FromJson<MatchRecord>(File.ReadAllText(path));

                if (record == null || record.Version != MatchRecord.CurrentVersion)
                {
                    Debug.LogWarning($"Replay {path} is version {record?.Version}, expected {MatchRecord.CurrentVersion}");
                    return null;
                }

                return record;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Couldn't read replay {path}: {e.Message}");
                return null;
            }
        }

        public static List<string> ListFiles()
        {
            if (!Directory.Exists(Folder))
            {
                return new List<string>();
            }

            return Directory.GetFiles(Folder, "*" + Extension)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .ToList();
        }

        public static bool TryGetLatestIncomplete(out string path, out MatchRecord record)
        {
            foreach (string file in ListFiles())
            {
                MatchRecord loaded = Load(file);

                if (loaded != null && !loaded.Complete && loaded.Turns.Count > 0)
                {
                    path = file;
                    record = loaded;
                    return true;
                }
            }

            path = null;
            record = null;
            return false;
        }

        public static void PruneOldFiles()
        {
            foreach (string path in ListFiles().Skip(MaxFiles))
            {
                File.Delete(path);
            }
        }
    }
}
