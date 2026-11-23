using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace ClutterHunt
{
    public sealed class LevelPresentationCatalog : ScriptableObject
    {
        public const string ResourceKey="Levels/LevelPresentationCatalog";
        [Serializable] public sealed class Entry { public int levelId; public string resourceKey; }
        public Entry[] entries;
        public string KeyFor(int level)
        {
            Validate();
            foreach(var entry in entries) if(entry.levelId==level)return entry.resourceKey;
            return null;
        }
        public void Validate()
        {
            if(entries==null || entries.Length!=LevelCatalog.Count)throw new InvalidDataException("Incomplete level catalog.");
            var ids=new HashSet<int>();var keys=new HashSet<string>(StringComparer.Ordinal);
            foreach(var entry in entries)
                if(entry==null || entry.levelId<1 || entry.levelId>LevelCatalog.Count || !ids.Add(entry.levelId) ||
                    string.IsNullOrWhiteSpace(entry.resourceKey) || entry.resourceKey.StartsWith("/") ||
                    entry.resourceKey.Contains("..") || !keys.Add(entry.resourceKey))
                    throw new InvalidDataException("Invalid or duplicate level catalog entry.");
        }
    }
}
