using System.Collections.Generic;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ClutterHunt
{
    [DisallowMultipleComponent]
    public sealed class GameAudioView : ClutterHuntController
    {
        public const string ResourceKey="Audio/GameAudio";
        private static GameAudioView instance;
        public static GameAudioView Current=>instance;
        private IArchitecture architecture;
        private UserSettingsModel settings;
        private GameAudioLibrary library;
        private AudioSource music,correct,stash,complete,blocked,click,coinReward,starReward;
        private readonly List<IUnRegister> subscriptions=new List<IUnRegister>();
        private bool sceneAllowed,applicationPaused,focused=true,musicStarted,victoryPlayed,missingWarning;
        private bool trackFinished,restorePending,restorePosition;
        private int resumeSample;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic(){instance=null;}
        public static GameAudioView Ensure()
        {
            if(instance==null)instance=FindObjectOfType<GameAudioView>();
            if(instance==null)instance=new GameObject("Game Audio").AddComponent<GameAudioView>();
            instance.Initialize(ClutterHuntApp.Interface);
            return instance;
        }
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);
            music=CreateSource("Music");correct=CreateSource("Correct Pickup");
            stash=CreateSource("Stash Pickup");complete=CreateSource("Basket Complete");blocked=CreateSource("Blocked Pickup");click=CreateSource("Button Click");coinReward=CreateSource("Coin Reward");starReward=CreateSource("Star Reward");
        }
        private AudioSource CreateSource(string name)
        {
            var child=new GameObject(name);child.transform.SetParent(transform,false);
            var source=child.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;
            source.loop=false;source.dopplerLevel=0;return source;
        }
        private void OnEnable()
        {
            if(instance!=this)return;
            SceneManager.sceneLoaded+=OnSceneLoaded;Subscribe();
            if(musicStarted)restorePending=true;
            RenderMusic();
        }
        private void Initialize(IArchitecture current)
        {
            if(!ReferenceEquals(architecture,current))
            {
                Unsubscribe();architecture=current;settings=current.GetModel<UserSettingsModel>();Subscribe();
                victoryPlayed=false;
            }
            if(library==null)
            {
                library=Resources.Load<GameAudioLibrary>(ResourceKey);
                if(library==null)
                {
                    if(!missingWarning){Debug.LogWarning("Missing game audio library: "+ResourceKey,this);missingWarning=true;}
                }
                else
                {
                    missingWarning=false;correct.clip=library.correctPickup;stash.clip=library.stashPickup;complete.clip=library.basketComplete;blocked.clip=library.blockedPickup;click.clip=library.buttonClick;coinReward.clip=library.coinReward;
                    starReward.clip=library.starRewards!=null&&library.starRewards.Length==3?library.starRewards[2]:null;
                    correct.volume=stash.volume=complete.volume=blocked.volume=click.volume=coinReward.volume=starReward.volume=library.soundVolume;
                    if(library.backgroundLoop==null||correct.clip==null||stash.clip==null||complete.clip==null||blocked.clip==null||click.clip==null||coinReward.clip==null||starReward.clip==null||library.starRewards[0]==null||library.starRewards[1]==null)
                        Debug.LogWarning("Game audio library has a missing clip: "+ResourceKey,this);
                }
            }
            ApplyScene(SceneManager.GetActiveScene());RenderSound();
        }
        private void Subscribe()
        {
            if(settings==null||subscriptions.Count!=0||!isActiveAndEnabled)return;
            subscriptions.Add(settings.Music.Register(_=>RenderMusic()));
            subscriptions.Add(settings.Sound.Register(_=>RenderSound()));
        }
        private void Unsubscribe()
        {foreach(var subscription in subscriptions)subscription.UnRegister();subscriptions.Clear();}
        private void OnSceneLoaded(Scene scene,LoadSceneMode mode)
        {
            if(mode==LoadSceneMode.Additive)return;
            Initialize(ClutterHuntApp.Interface);
        }
        private void ApplyScene(Scene scene)
        {
            sceneAllowed=scene.name=="MainMenu"||scene.name==LevelCatalog.GameplayScene;
            if(scene.name=="MainMenu")BeginRound();
            else if(music.clip==null&&library!=null)SelectMusic(library.backgroundLoop,true,library.musicVolume);
            if(!sceneAllowed)StopEffects();RenderMusic();
        }
        public void BeginRound()
        {
            victoryPlayed=false;
            if(library!=null)SelectMusic(library.backgroundLoop,true,library.musicVolume);
        }
        public void PlayVictory()
        {
            if(victoryPlayed)return;
            victoryPlayed=true;
            // The victory popup plays the two original video soundtracks in sync.
            SelectMusic(null,false,0);
        }
        private void SelectMusic(AudioClip clip,bool loop,float volume)
        {
            if(music.clip!=clip||music.loop!=loop)
            {music.Stop();music.clip=clip;music.loop=loop;musicStarted=false;trackFinished=false;restorePending=false;restorePosition=false;resumeSample=0;}
            music.volume=volume;RenderMusic();
        }
        private bool CanPlay=>isActiveAndEnabled&&sceneAllowed&&!applicationPaused&&focused;
        private void RenderMusic()
        {
            if(music==null||restorePending)return;
            if(!CanPlay||settings==null||!settings.Music.Value||music.clip==null){music.Pause();return;}
            if(!musicStarted)
            {
                music.Play();
                if(restorePosition)music.timeSamples=Mathf.Clamp(resumeSample,0,music.clip.samples-1);
                restorePosition=false;musicStarted=true;
            }
            else music.UnPause();
        }
        private void Update()
        {
            // A reactivated parent stops child sources. Restore after their activation, not in OnEnable.
            if(restorePending)
            {
                restorePending=false;
                if(!trackFinished){musicStarted=false;restorePosition=true;}
                RenderMusic();
            }
            if(music==null||!musicStarted||music.clip==null)return;
            if(music.isPlaying)resumeSample=music.timeSamples;
            else if(!music.loop&&CanPlay&&settings!=null&&settings.Music.Value)trackFinished=true;
        }
        private void RenderSound()
        {if(!CanPlay||settings==null||!settings.Sound.Value)StopEffects();}
        public void PlayPickup(PickupStatus status)
        {
            if(status==PickupStatus.Order)PlayEffect(correct);
            else if(status==PickupStatus.Stash)PlayEffect(stash);
            else if(status==PickupStatus.Covered)PlayEffect(blocked);
        }
        public void PlayBasketComplete(){PlayEffect(complete);}
        public void PlayStarReward(int count)
        {
            StopStarReward();
            if(count<=0||library==null||library.starRewards==null)return;
            var index=Mathf.Clamp(count,1,3)-1;if(index>=library.starRewards.Length)return;
            starReward.clip=library.starRewards[index];PlayEffect(starReward);
        }
        public void StopStarReward(){if(starReward!=null)starReward.Stop();}
        public void PlayCoinReward(){PlayEffect(coinReward);}
        public void StopCoinReward(){if(coinReward!=null)coinReward.Stop();}
        public static void PlayButtonClick(){if(instance!=null)instance.PlayEffect(instance.click);}
        private void PlayEffect(AudioSource source)
        {if(CanPlay&&settings!=null&&settings.Sound.Value&&source!=null&&source.clip!=null)source.Play();}
        private void StopEffects()
        {if(correct!=null)correct.Stop();if(stash!=null)stash.Stop();if(complete!=null)complete.Stop();if(blocked!=null)blocked.Stop();if(click!=null)click.Stop();if(coinReward!=null)coinReward.Stop();StopStarReward();}
        private void OnApplicationPause(bool paused)
        {applicationPaused=paused;if(paused)StopEffects();RenderMusic();}
#if !UNITY_EDITOR
        private void OnApplicationFocus(bool focus)
        {focused=focus;if(!focus)StopEffects();RenderMusic();}
#endif
        private void OnDisable()
        {SceneManager.sceneLoaded-=OnSceneLoaded;Unsubscribe();if(music!=null){if(music.isPlaying)resumeSample=music.timeSamples;music.Pause();}StopEffects();}
        private void OnDestroy()
        {SceneManager.sceneLoaded-=OnSceneLoaded;Unsubscribe();if(instance==this)instance=null;}
    }
}
