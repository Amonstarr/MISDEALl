using UnityEngine;

namespace ThePerfectLoser.Audio
{
    /// <summary>
    /// Null-safe singleton audio hub. Plays clips from AudioLibrary when assigned,
    /// and silently no-ops when Day-1 placeholder slots are left empty.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;
        public static AudioManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = FindFirstObjectByType<AudioManager>();
                    if (instance == null)
                    {
                        var go = new GameObject("AudioManager");
                        instance = go.AddComponent<AudioManager>();
                    }
                }
                return instance;
            }
        }

        [SerializeField] private AudioLibrary audioLibrary;
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Hover SFX Tuning")]
        [SerializeField] [Range(0f, 1f)] private float cardHoverVolumeScale = 0.3f;
        [SerializeField] private float cardHoverCooldownSeconds = 0.05f;

        private float lastCardHoverTime = -999f;

        public AudioLibrary Library => audioLibrary;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);
            EnsureAudioSources();
        }

        public void SetLibrary(AudioLibrary library)
        {
            audioLibrary = library;
            SyncVolumes();
        }

        private void EnsureAudioSources()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
                bgmSource.loop = true;
                bgmSource.playOnAwake = false;
            }

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.loop = false;
                sfxSource.playOnAwake = false;
            }

            SyncVolumes();
        }

        private void SyncVolumes()
        {
            if (audioLibrary == null)
            {
                return;
            }

            if (bgmSource != null)
            {
                bgmSource.volume = audioLibrary.bgmVolume;
            }
            if (sfxSource != null)
            {
                sfxSource.volume = audioLibrary.sfxVolume;
            }
        }

        public void PlayBGM(AudioClip clip)
        {
            EnsureAudioSources();
            if (clip == null)
            {
                return;
            }

            if (bgmSource.clip == clip && bgmSource.isPlaying)
            {
                return;
            }

            SyncVolumes();
            bgmSource.clip = clip;
            bgmSource.Play();
        }

        public void PlaySFX(AudioClip clip, float pitch = 1f, float volumeScale = 1f)
        {
            EnsureAudioSources();
            if (clip == null)
            {
                return;
            }

            SyncVolumes();
            sfxSource.pitch = pitch;
            float baseVol = audioLibrary != null ? audioLibrary.sfxVolume : 1f;
            sfxSource.PlayOneShot(clip, baseVol * Mathf.Clamp01(volumeScale));
        }

        public void PlayMainMenuBGM() => PlayBGM(audioLibrary != null ? audioLibrary.MainMenuBGM : null);
        public void PlayBattleBGM() => PlayBGM(audioLibrary != null ? audioLibrary.BattleBGM : null);

        public void PlayCardHover()
        {
            if (Time.unscaledTime - lastCardHoverTime < cardHoverCooldownSeconds)
            {
                return;
            }

            lastCardHoverTime = Time.unscaledTime;
            PlaySFX(audioLibrary != null ? audioLibrary.CardHoverSFX : null, 1.0f, cardHoverVolumeScale);
        }
        public void PlayCardSelect() => PlaySFX(audioLibrary != null ? audioLibrary.CardSelectSFX : null);
        public void PlayCardReveal() => PlaySFX(audioLibrary != null ? audioLibrary.CardRevealSFX : null);
        public void PlayCardEffect() => PlaySFX(audioLibrary != null ? audioLibrary.CardEffectSFX : null);
        public void PlayRoundWin() => PlaySFX(audioLibrary != null ? audioLibrary.RoundWinSFX : null);
        public void PlayRoundLose() => PlaySFX(audioLibrary != null ? audioLibrary.RoundLoseSFX : null);
        public void PlayGameOver() => PlaySFX(audioLibrary != null ? audioLibrary.GameOverSFX : null);
        public void PlayVictory() => PlaySFX(audioLibrary != null ? audioLibrary.VictorySFX : null);
    }
}
