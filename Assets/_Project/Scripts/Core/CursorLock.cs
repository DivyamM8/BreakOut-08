using UnityEngine;

namespace BreakOut08.Core
{
    /// <summary>
    /// Locks and hides the mouse cursor while enabled. The pause menu and Game Over switch it off to free the cursor.
    /// In the Editor, Esc releases the cursor; click the Game view to lock it again.
    /// </summary>
    public class CursorLock : MonoBehaviour
    {
        private void OnEnable()
        {
            Lock();
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && isActiveAndEnabled)
                Lock();
        }

        private static void Lock()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
