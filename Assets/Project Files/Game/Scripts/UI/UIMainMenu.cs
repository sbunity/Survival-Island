using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Watermelon
{
    public class UIMainMenu : UIPage
    {
        [SerializeField] RectTransform safeAreaRectTransform;

        [Space]
        [SerializeField] Button playButton;
        [SerializeField] Button newGameButton;
        [SerializeField] Button quitButton;

        [Space]
        [SerializeField] GameObject newGameConfirmationPopUp;
        [SerializeField] Button newGameConfirmedButton;
        [SerializeField] Button newGameCancelButton;

        private const string IntroComicSceneName = "IntroComic";

        private static readonly bool IntroCutsceneEnabled = true;

        public override void Init()
        {
            SafeAreaAdapter.RegisterRectTransform(safeAreaRectTransform);

            playButton.onClick.AddListener(OnPlayButtonClicked);
            newGameButton.onClick.AddListener(OnNewGameButtonClicked);

            newGameConfirmedButton.onClick.AddListener(OnNewGameConfirmedButtonClicked);
            newGameCancelButton.onClick.AddListener(OnNewGameCanceledButtonClicked);


#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Destroy(quitButton.gameObject);
#else 
            quitButton.onClick.AddListener(OnQuitButtonClicked);
#endif
        }

        #region Show/Hide

        protected override void OnShow()
        {
            GameTelemetry.AppLoaded();

            NotifyOpened();
        }

        protected override void OnHide()
        {
            NotifyClosed();
        }

        #endregion

        #region Buttons

        public void OnPlayButtonClicked()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.GetClip("button_sound"));

            GameTelemetry.MenuPlayClicked(IntroCutsceneEnabled && !IntroComicSave.IsWatched);

            Overlay.Show(0.3f, () =>
            {
                if(IntroCutsceneEnabled && !IntroComicSave.IsWatched)
                {
                    SceneManager.LoadScene(IntroComicSceneName);
                }
                else
                {
                    SceneManager.LoadScene("Game");
                }
            });
        }

        public void OnNewGameButtonClicked()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.GetClip("button_sound"));

            newGameConfirmationPopUp.SetActive(true);
        }

        public void OnNewGameConfirmedButtonClicked()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.GetClip("button_sound"));

            newGameConfirmationPopUp.SetActive(false);

            GameTelemetry.NewGameStarted();

            PlaythroughSave.StartOver(WorldController.Database);

            Overlay.Show(0.3f, () =>
            {
                SceneManager.LoadScene(IntroCutsceneEnabled ? IntroComicSceneName : "Game");

                Overlay.Hide(0.3f, null);
            });
        }

        public void OnNewGameCanceledButtonClicked()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.GetClip("button_sound"));

            newGameConfirmationPopUp.SetActive(false);
        }

        public void OnQuitButtonClicked()
        {
#if MODULE_HAPTIC
            Haptic.Play(Haptic.HAPTIC_LIGHT);
#endif

            AudioController.PlaySound(AudioController.GetClip("button_sound"));

            GameTelemetry.GameQuit(GameTelemetry.QUIT_SOURCE_MENU);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        #endregion
    }


}
