#if UNITY_EDITOR && MODULE_INPUT_SYSTEM
using UnityEngine;
using UnityEngine.InputSystem;

namespace Watermelon
{
    // Editor only. The test window of Unity IAP ("Fake Store") is drawn with IMGUI, which doesn't receive
    // clicks when the project uses only the new Input System, so its buttons are pressed with the keyboard:
    // Y - Buy, N - Cancel.
    public class FakeStoreKeyboardInput : MonoBehaviour
    {
        private const string WINDOW_OBJECT_NAME = "UIFakeStoreWindow";

        private bool isWindowOpened;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            GameObject inputObject = new GameObject("[Editor] Fake Store Keyboard Input");
            inputObject.AddComponent<FakeStoreKeyboardInput>();

            DontDestroyOnLoad(inputObject);
        }

        private void Update()
        {
            GameObject windowObject = GameObject.Find(WINDOW_OBJECT_NAME);
            if (windowObject == null)
            {
                isWindowOpened = false;

                return;
            }

            if (!isWindowOpened)
            {
                isWindowOpened = true;

                Debug.Log("[Fake Store]: Press Y to buy or N to cancel.");
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.yKey.wasPressedThisFrame)
                windowObject.SendMessage("OnOkClicked");
            else if (keyboard.nKey.wasPressedThisFrame)
                windowObject.SendMessage("OnCancelClicked");
        }
    }
}
#endif
