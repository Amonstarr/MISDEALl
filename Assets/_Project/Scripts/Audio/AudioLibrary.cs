using UnityEngine;

namespace ThePerfectLoser.Audio
{
    /// <summary>
    /// Centralized ScriptableObject holding BGM and SFX clip slots.
    /// Assign real AudioClips in the Inspector on Day 2 without touching any C# code.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "ThePerfectLoser/Audio Library")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Music")]
        public AudioClip MainMenuBGM;
        public AudioClip BattleBGM;

        [Header("Card & UI SFX")]
        public AudioClip CardHoverSFX;
        public AudioClip CardSelectSFX;
        public AudioClip CardRevealSFX;
        public AudioClip CardEffectSFX;

        [Header("Outcome SFX")]
        public AudioClip RoundWinSFX;
        public AudioClip RoundLoseSFX;
        public AudioClip GameOverSFX;
        public AudioClip VictorySFX;

        [Header("Mix Levels")]
        [Range(0f, 1f)] public float bgmVolume = 0.45f;
        [Range(0f, 1f)] public float sfxVolume = 0.85f;
    }
}
