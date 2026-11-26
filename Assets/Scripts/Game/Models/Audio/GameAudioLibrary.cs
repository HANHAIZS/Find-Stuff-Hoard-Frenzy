using UnityEngine;
namespace ClutterHunt
{
    // Project-owned authored audio; preferences remain in UserSettingsModel.
    public sealed class GameAudioLibrary : ScriptableObject
    {
        public AudioClip backgroundLoop, victory, correctPickup, stashPickup, basketComplete, blockedPickup, buttonClick, coinReward;
        public AudioClip[] starRewards;
        [Range(0,1)] public float musicVolume=.35f;
        [Range(0,1)] public float victoryVolume=.65f;
        [Range(0,1)] public float soundVolume=.8f;
    }
}
