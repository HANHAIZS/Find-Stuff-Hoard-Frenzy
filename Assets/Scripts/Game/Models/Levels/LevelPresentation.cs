using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace ClutterHunt
{
    // One level's direct dependencies. The light catalog never references these assets.
    public sealed class LevelPresentation : ScriptableObject
    {
        public int levelId;
        public TextAsset encryptedLevel;
        public Sprite background;
        public Sprite[] itemSprites;
        public bool horizontalRoom;
        public int nextLevel;
        public Material backgroundExtension;
        public LevelDefinition Validate(int requestedLevel)
        {
            if(levelId!=requestedLevel || levelId<1 || levelId>LevelCatalog.Count)
                throw new InvalidDataException("Presentation level identity does not match its request.");
            if(background==null || encryptedLevel==null || itemSprites==null || itemSprites.Length==0)
                throw new InvalidDataException("Missing level presentation resources.");
            if(nextLevel!=(levelId==LevelCatalog.Count?0:levelId+1) || horizontalRoom!=(LevelCatalog.LegacyNumber(levelId)!=1))
                throw new InvalidDataException("Invalid level navigation or room layout.");
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var sprite in itemSprites)
                if(sprite==null || !names.Add(sprite.name))
                    throw new InvalidDataException("Missing or duplicate item Sprite.");
            var definition=EncryptedLevelReader.Read(encryptedLevel.bytes);
            if(definition.fitArtwork && (definition.artworkSize.x<=0 || definition.artworkSize.y<=0 ||
                definition.backgroundScale<=0 || definition.timeLimitSeconds<=0))
                throw new InvalidDataException("Invalid authored square artwork layout or time budget.");
            foreach(var shape in definition.shapes)
                if(shape==null || !names.Contains(shape.sprite))
                    throw new InvalidDataException("Missing Sprite for a level shape.");
            if(horizontalRoom && !definition.fitArtwork && (backgroundExtension==null || backgroundExtension.shader==null ||
                !backgroundExtension.HasProperty("_BottomTex") || backgroundExtension.GetTexture("_BottomTex")==null ||
                !backgroundExtension.HasProperty("_SourceHeight") || !backgroundExtension.HasProperty("_ExtensionPixels") ||
                !backgroundExtension.HasProperty("_BottomUvMaxY")))
                throw new InvalidDataException("Missing authored background extension.");
            return definition;
        }
    }
}
