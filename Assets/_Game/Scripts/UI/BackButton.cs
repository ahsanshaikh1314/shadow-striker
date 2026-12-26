using System.Collections.Generic;
using ShadowStrike.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ShadowStrike.UI
{
    /// <summary>
    /// Marks what the phone's Back does on a screen: it presses this button, or, on an object without one, leaves
    /// for the main menu. Of those showing, the one with the greatest depth answers. PhoneBack listens for Back.
    /// </summary>
    public class BackButton : MonoBehaviour
    {
        [SerializeField] private int depth = 10;

        private static readonly List<BackButton> Shown = new List<BackButton>();

        private void OnEnable() => Shown.Add(this);
        private void OnDisable() => Shown.Remove(this);

        /// <summary>Goes one step back. False if nothing on screen says how.</summary>
        public static bool GoBack()
        {
            BackButton top = null;
            Button press = null;
            foreach (BackButton back in Shown)
            {
                if (top != null && back.depth <= top.depth) continue;
                if (back.TryGetComponent(out Button button) && !button.IsInteractable()) continue;
                top = back;
                press = button;
            }
            if (top == null) return false;
            if (press != null) press.onClick.Invoke();
            else if (GameManager.Instance != null) GameManager.Instance.LoadMainMenu();
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Shown.Clear();
    }
}
