using System;
using UnityEngine;

namespace ClutterHunt
{
    [Serializable]
    public sealed class LevelDefinition
    {
        public string title;
        // Missing fields preserve the legacy 15-minute, portrait-room behavior.
        public int timeLimitSeconds;
        public bool fitArtwork;
        public Vector2 artworkSize;
        public float backgroundScale;
        public float coverageThreshold;
        public bool tapToUnlockExtras;
        public LevelOrder[] orders;
        public LevelPlacement[] placements;
        public LevelShape[] shapes;
    }

    [Serializable]
    public sealed class LevelOrder
    {
        public int category;
        public string label;
        public int target;
    }

    [Serializable]
    public sealed class LevelPlacement
    {
        public int shape;
        public Vector2 position;
        public Vector2 scale;
        public float angle;
    }

    [Serializable]
    public sealed class LevelShape
    {
        public string sprite;
        // Authored canvas in the same pixel coordinates as outline; zero preserves legacy Sprite.rect sizing.
        public Vector2 displaySize;
        public int category;
        public Vector2[] outline;
        public LevelRing[] rings;
    }

    [Serializable]
    public sealed class LevelRing
    {
        public Vector2[] points;
    }
}
