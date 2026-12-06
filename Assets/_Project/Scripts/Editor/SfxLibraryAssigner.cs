using ThePerfectLoser.Audio;
using UnityEditor;
using UnityEngine;

namespace ThePerfectLoser.EditorTools
{
    /// <summary>
    /// Editor utility that assigns the 8 imported SFX clips from Assets/_Project/Audio/
    /// into DefaultAudioLibrary.asset (referenced by AudioManager in MainMenu and BattleScene).
    /// Does not modify any gameplay scripts or trigger logic.
    /// </summary>
    [InitializeOnLoad]
    public static class SfxLibraryAssigner
    {
        private const string LibraryPath = "Assets/_Project/ScriptableObjects/Audio/DefaultAudioLibrary.asset";
        private const string AudioFolder = "Assets/_Project/Audio";

        private const string MainMenuBgmPath = AudioFolder + "/BGM_MainMenu.mp3";
        private const string BattleBgmPath = AudioFolder + "/BGM_Gameplay.mp3";

        private const string HoverClipPath = AudioFolder + "/Select Card.mp3";
        private const string SelectClipPath = AudioFolder + "/JDSherbert - Tabletop Games SFX Pack - Piece Impact - 1.wav";
        private const string RevealClipPath = AudioFolder + "/JDSherbert - Tabletop Games SFX Pack - Paper Flip - 1.wav";
        private const string EffectClipPath = AudioFolder + "/Cat_s Eye.wav";
        private const string RoundWinClipPath = AudioFolder + "/Defuse Card.mp3";
        private const string RoundLoseClipPath = AudioFolder + "/Paw Bomb.mp3";
        private const string GameOverClipPath = AudioFolder + "/Chaos Paw.mp3";
        private const string VictoryClipPath = AudioFolder + "/Purr-tect.mp3";

        static SfxLibraryAssigner()
        {
            EditorApplication.delayCall += AutoAssignIfPending;
        }

        private static void AutoAssignIfPending()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (library == null)
            {
                return;
            }

            AudioClip victoryClip = AssetDatabase.LoadAssetAtPath<AudioClip>(VictoryClipPath);
            AudioClip hoverClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HoverClipPath);
            AudioClip menuBgm = AssetDatabase.LoadAssetAtPath<AudioClip>(MainMenuBgmPath);
            AudioClip battleBgm = AssetDatabase.LoadAssetAtPath<AudioClip>(BattleBgmPath);
            if (victoryClip == null || hoverClip == null || menuBgm == null || battleBgm == null)
            {
                return;
            }

            if (library.VictorySFX != victoryClip ||
                library.CardHoverSFX != hoverClip ||
                library.MainMenuBGM != menuBgm ||
                library.BattleBGM != battleBgm)
            {
                AssignAllSfxClips();
            }
        }

        [MenuItem("Tools/ThePerfectLoser/Assign Imported SFX to AudioLibrary")]
        public static void AssignAllSfxClips()
        {
            AssetDatabase.Refresh();

            AudioLibrary library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (library == null)
            {
                Debug.LogError($"[Audio] DefaultAudioLibrary not found at {LibraryPath}.");
                return;
            }

            library.MainMenuBGM = LoadRequiredClip(MainMenuBgmPath);
            library.BattleBGM = LoadRequiredClip(BattleBgmPath);

            library.CardHoverSFX = LoadRequiredClip(HoverClipPath);
            library.CardSelectSFX = LoadRequiredClip(SelectClipPath);
            library.CardRevealSFX = LoadRequiredClip(RevealClipPath);
            library.CardEffectSFX = LoadRequiredClip(EffectClipPath);
            library.RoundWinSFX = LoadRequiredClip(RoundWinClipPath);
            library.RoundLoseSFX = LoadRequiredClip(RoundLoseClipPath);
            library.GameOverSFX = LoadRequiredClip(GameOverClipPath);
            library.VictorySFX = LoadRequiredClip(VictoryClipPath);

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[Audio] Assigned 2 BGM & 8 SFX clips to DefaultAudioLibrary.asset (used by MainMenu & BattleScene).");
        }

        private static AudioClip LoadRequiredClip(string assetPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                Debug.LogWarning($"[Audio] Could not load AudioClip at {assetPath}.");
            }
            return clip;
        }
    }
}
