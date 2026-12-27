using Microsoft.Xna.Framework.Input;

namespace Blade.MG.UI.Events
{
    public class UIKeyEvent : UIEvent
    {
        public Keys Key;

        /// <summary>What the key types on a US keyboard, or null if that's nothing.</summary>
        public string KeyChar;

        /// <summary>
        /// Whether what was really typed is sent separately, as a UITextInputEvent. If so, KeyChar only says
        /// that this is a key for typing, and mustn't be typed as well.
        /// </summary>
        public bool IsTextSentSeparately;

        /// <summary>Whether this press comes from holding the key down, instead of from pressing it again.</summary>
        public bool IsRepeat;

        public bool Shift;
        public bool LeftShift;
        public bool RightShift;

        /// <summary>For shortcuts. On a Mac, Cmd counts as Ctrl.</summary>
        public bool Ctrl;
        public bool LeftCtrl;
        public bool RightCtrl;

        public bool Alt;
        public bool LeftAlt;
        public bool RightAlt;

        public bool CapsLock;
        public bool NumLock;

        public UIKeyEvent()
        {

        }

        public UIKeyEvent(KeyboardState keyboardState)
        {
            // Update Key State
            LeftShift = keyboardState.IsKeyDown(Keys.LeftShift);
            RightShift = keyboardState.IsKeyDown(Keys.RightShift);
            Shift = LeftShift || RightShift;

            LeftCtrl = keyboardState.IsKeyDown(Keys.LeftControl);
            RightCtrl = keyboardState.IsKeyDown(Keys.RightControl);
            Ctrl = IsCtrlDown(keyboardState);

            LeftAlt = keyboardState.IsKeyDown(Keys.LeftAlt);
            RightAlt = keyboardState.IsKeyDown(Keys.RightAlt);
            Alt = LeftAlt || RightAlt;

            CapsLock = keyboardState.CapsLock;
            NumLock = keyboardState.NumLock;

        }

        internal static bool IsMac { get; set; } = OperatingSystem.IsMacOS(); // Tests change it

        /// <summary>What to call the key for shortcuts, e.g. in "Save (Ctrl+S)".</summary>
        public static string CtrlName => IsMac ? "Cmd" : "Ctrl";

        /// <summary>Whether the key for shortcuts is down: Ctrl, or Cmd on a Mac.</summary>
        public static bool IsCtrlDown(KeyboardState keyboardState) =>
            keyboardState.IsKeyDown(Keys.LeftControl) || keyboardState.IsKeyDown(Keys.RightControl)
            || (IsMac && (keyboardState.IsKeyDown(Keys.LeftWindows) || keyboardState.IsKeyDown(Keys.RightWindows)));
    }
}
