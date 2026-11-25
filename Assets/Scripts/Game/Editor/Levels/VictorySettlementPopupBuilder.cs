using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;
namespace ClutterHunt.Editor
{
    public static class VictorySettlementPopupBuilder
    {
        public const string Path = "Assets/Resources/Prefabs/UI/Popups/VictorySettlementPopup.prefab";
        public static void AuthorCelebrationVideo(GameObject root)
        {
            var celebration = root.transform.Find("PopupContent/Celebration");
            if (celebration == null) throw new InvalidOperationException("Victory celebration host is missing.");
            foreach (var name in new[] { "Logo Video", "Characters Video", "Video Players" })
            {
                var existing = celebration.Find(name);
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            var players = new GameObject("Video Players");
            players.transform.SetParent(celebration, false);
            var binding = new SerializedObject(root.GetComponent<VictorySettlementPopupView>());
            foreach (var name in new[] { "Characters", "Logo" })
            {
                var clip = AssetDatabase.LoadAssetAtPath<VideoClip>("Assets/Art/Video/Victory/Victory" + name + ".webm");
                if (clip == null) throw new InvalidOperationException("Missing victory video: " + name);
                var image = Rect(name + " Video", celebration,
                    new Vector2(498, 498f * clip.height / clip.width), Vector2.zero).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.gameObject.SetActive(false);
                var playerObject = new GameObject(name + " Player");
                playerObject.transform.SetParent(players.transform, false);
                var player = playerObject.AddComponent<VideoPlayer>();
                player.clip = clip;
                player.playOnAwake = false;
                player.isLooping = false;
                var audio = playerObject.AddComponent<AudioSource>();
                audio.playOnAwake = false; audio.loop = false; audio.spatialBlend = 0;
                audio.dopplerLevel = 0; audio.volume = .65f;
                player.audioOutputMode = VideoAudioOutputMode.AudioSource;
                player.controlledAudioTrackCount = 1;
                player.EnableAudioTrack(0, true);
                player.SetTargetAudioSource(0, audio);
                player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                var prefix = name == "Logo" ? "logo" : "characters";
                binding.FindProperty(prefix + "Video").objectReferenceValue = player;
                binding.FindProperty(prefix + "VideoImage").objectReferenceValue = image;
            }
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.sizeDelta = size; r.anchoredPosition = position; return r;
        }
        private static Sprite Art(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Missing victory Sprite: " + path);
            return sprite;
        }
        private static Image Picture(string name, Transform parent, string path, Vector2 size, Vector2 position)
        {
            var image = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
            image.sprite = path == null ? null : Art(path); image.preserveAspect = path != null; image.raycastTarget = false; return image;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget = true; var b = image.gameObject.AddComponent<Button>(); b.targetGraphic = image;
            b.navigation = new Navigation { mode = Navigation.Mode.None }; b.transition = Selectable.Transition.None; return b;
        }
        private static void Rays(string name, Transform parent, Vector2 size, Vector2 position, Color tint, bool upperHalf = false)
        {
            var r = Rect(name, parent, size, position).gameObject.AddComponent<VictoryRaysGraphic>(); r.color = tint; r.raycastTarget = false;
            var binding = new SerializedObject(r); binding.FindProperty("upperHalf").boolValue = upperHalf; binding.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void AuthorCoinRewardUI(GameObject root)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring.");
            var pile=(RectTransform)root.transform.Find("PopupContent/Settlement/Coins");
            var font=root.transform.Find("PopupContent/Settlement/Timer/Time").GetComponent<Text>().font;
            var amount=pile.Find("Reward Amount");
            if(amount==null)
            {
                var text=Rect("Reward Amount",pile,new Vector2(68,42),new Vector2(45,-34)).gameObject.AddComponent<Text>();
                text.font=font;text.fontSize=34;text.text="30";text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;
                var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(126,72,12,255);outline.effectDistance=new Vector2(2,-2);amount=text.transform;
            }
            var amountText=amount.GetComponent<Text>();
            amountText.rectTransform.sizeDelta=new Vector2(76,56);amountText.horizontalOverflow=HorizontalWrapMode.Overflow;amountText.verticalOverflow=VerticalWrapMode.Overflow;
            var wallet=root.transform.Find("Wallet HUD");
            if(wallet==null)
            {
                wallet=Rect("Wallet HUD",root.transform,new Vector2(208,76),new Vector2(-240,678));
                Picture("AmountPanel",wallet,"Assets/Sprites/UI/MainMenu/Wallet/AmountPanel.png",new Vector2(164,64),new Vector2(18,0));
                Picture("Icon",wallet,"Assets/Sprites/UI/MainMenu/Wallet/Coins.png",new Vector2(64,72),new Vector2(-54,0));
                var balance=Rect("Balance",wallet,new Vector2(138,50),new Vector2(26,0)).gameObject.AddComponent<Text>();
                balance.font=font;balance.fontSize=30;balance.resizeTextForBestFit=true;balance.resizeTextMinSize=18;balance.resizeTextMaxSize=30;
                balance.text="1600";balance.color=new Color32(153,77,42,255);balance.alignment=TextAnchor.MiddleCenter;balance.raycastTarget=false;
            }
            var effects=root.transform.Find("Coin Reward Effects");
            if(effects==null)
            {
                var rect=Rect("Coin Reward Effects",root.transform,Vector2.zero,Vector2.zero);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;effects=rect;
            }
            wallet.SetAsLastSibling();
            var binding=new SerializedObject(root.GetComponent<VictorySettlementPopupView>());
            binding.FindProperty("rewardWallet").objectReferenceValue=wallet;
            binding.FindProperty("coinPile").objectReferenceValue=pile;
            binding.FindProperty("coinEffects").objectReferenceValue=effects;
            binding.FindProperty("coinIcon").objectReferenceValue=wallet.Find("Icon").GetComponent<Image>();
            binding.FindProperty("coinBalance").objectReferenceValue=wallet.Find("Balance").GetComponent<Text>();
            binding.FindProperty("rewardAmount").objectReferenceValue=amount.GetComponent<Text>();
            binding.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Path) != null) throw new InvalidOperationException("Victory popup already exists; preserve authored changes.");
            foreach (var name in new[] { "StarLeft", "StarCenter", "StarRight", "StarBase" })
            {
                var path = "Assets/Sprites/UI/Victory/" + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048; importer.SaveAndReimport();
            }
            var root = new GameObject("VictorySettlementPopup", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                var rect = (RectTransform)root.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                var view = root.AddComponent<VictorySettlementPopupView>();
                var dim = Picture("DimBackground", root.transform, null, new Vector2(720,1560), Vector2.zero); dim.color = new Color(0,0,0,.97f);
                dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
                var advance = Button(dim);
                var content = Rect("PopupContent", root.transform, new Vector2(498,1080), Vector2.zero);
                var logo = Rect("Celebration", content, new Vector2(498,1080), Vector2.zero);
                Picture("Logo", logo, "Assets/Sprites/UI/MainMenu/Transition/Logo.png", new Vector2(322,259), new Vector2(0,70));
                var settlement = Rect("Settlement", content, new Vector2(498,1080), Vector2.zero);
                Rays("StarRays",settlement,new Vector2(360,360),new Vector2(0,155),new Color(1,.84f,.12f,.55f),true);
                Picture("StarBase",settlement,"Assets/Sprites/UI/Victory/StarBase.png",new Vector2(414,207.38f),new Vector2(0,144));
                // Reference-matched fills reach the white inner wall; preserve original PNGs and aspect.
                var left = Picture("StarLeft",settlement,"Assets/Sprites/UI/Victory/StarLeft.png",new Vector2(112.23412f,109.60656f),new Vector2(-131.03724f,136.53476f));
                var center = Picture("StarCenter",settlement,"Assets/Sprites/UI/Victory/StarCenter.png",new Vector2(132.72951f,122.23113f),new Vector2(-0.69075f,165.27876f));
                var right = Picture("StarRight",settlement,"Assets/Sprites/UI/Victory/StarRight.png",new Vector2(112.32024f,110.44824f),new Vector2(129.94107f,136.08463f));
                var timer = Picture("Timer",settlement,"Assets/Sprites/UI/MainMenu/Wallet/AmountPanel.png",new Vector2(106,45),new Vector2(0,43));
                timer.color = Color.white;
                Picture("Clock",timer.transform,"Assets/Sprites/UI/EnergyShortage/Clock.png",new Vector2(35,42),new Vector2(-42,2));
                var time = Rect("Time",timer.transform,new Vector2(80,38),new Vector2(9,0)).gameObject.AddComponent<Text>();
                time.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf"); time.fontSize = 27; time.alignment = TextAnchor.MiddleCenter;
                time.color = new Color32(153,77,42,255); time.text = "1:11"; time.raycastTarget = false; time.horizontalOverflow = HorizontalWrapMode.Overflow;
                Rays("CoinRays",settlement,new Vector2(180,180),new Vector2(0,-65),new Color(1,1,1,.8f));
                Picture("Coins",settlement,"Assets/Sprites/UI/MainMenu/Shop/StarterBundle/Coins.png",new Vector2(98,91),new Vector2(0,-64));
                var button = Picture("Continue",settlement,"Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png",new Vector2(250,112),new Vector2(0,-199));
                var caption = Rect("Caption",button.transform,new Vector2(230,85),new Vector2(0,1)).gameObject.AddComponent<Text>();
                caption.font = time.font; caption.text = "Continue"; caption.fontSize = 47; caption.color = Color.white; caption.alignment = TextAnchor.MiddleCenter; caption.raycastTarget = false;
                var outline = caption.gameObject.AddComponent<Outline>(); outline.effectColor = new Color32(0,88,9,255); outline.effectDistance = new Vector2(2,-2);
                var binding = new SerializedObject(view);
                binding.FindProperty("content").objectReferenceValue = content;
                binding.FindProperty("backdrop").objectReferenceValue = dim.rectTransform;
                binding.FindProperty("celebration").objectReferenceValue = logo;
                binding.FindProperty("settlement").objectReferenceValue = settlement;
                binding.FindProperty("time").objectReferenceValue = time;
                binding.FindProperty("advance").objectReferenceValue = advance;
                binding.FindProperty("continueButton").objectReferenceValue = Button(button);
                var stars = binding.FindProperty("stars"); stars.arraySize = 3;
                stars.GetArrayElementAtIndex(0).objectReferenceValue = left; stars.GetArrayElementAtIndex(1).objectReferenceValue = center; stars.GetArrayElementAtIndex(2).objectReferenceValue = right;
                binding.ApplyModifiedPropertiesWithoutUndo(); settlement.gameObject.SetActive(false); root.SetActive(false);
                AuthorCoinRewardUI(root);
                AuthorCelebrationVideo(root);
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            var profile = AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report = UiPrefabValidator.Validate(Path,profile,UiPrefabKind.Popup);
            if (!report.IsValid) throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("VICTORY_POPUP_BUILD_OK " + report.ToMultilineString());
        }
    }
}
