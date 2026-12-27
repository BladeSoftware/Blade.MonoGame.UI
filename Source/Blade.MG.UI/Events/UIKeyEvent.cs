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

        public bool Shift;
        public bool LeftShift;
        public bool RightShift;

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
            Ctrl = LeftCtrl || RightCtrl;

            LeftAlt = keyboardState.IsKeyDown(Keys.LeftAlt);
            RightAlt = keyboardState.IsKeyDown(Keys.RightAlt);
            Alt = LeftAlt || RightAlt;

            CapsLock = keyboardState.CapsLock;
            NumLock = keyboardState.NumLock;

        }
    }
}
