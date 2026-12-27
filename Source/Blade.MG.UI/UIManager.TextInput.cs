using Blade.MG.Input;
using Blade.MG.UI.Controls;
using Blade.MG.UI.Events;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using MonoGame.Framework.Utilities;
using System.Runtime.CompilerServices;
using System.Text;

namespace Blade.MG.UI
{
    // Typed text comes from the operating system rather than from the keys that are down, since only it
    // knows the keyboard layout, accents that take two keys, and how fast the user wants keys to repeat.
    public partial class UIManager
    {
        // Elsewhere (consoles, phones, browsers) it's worked out from the keys, as if on a US keyboard, since
        // MonoGame may not send any text there. Asks MonoGame rather than .NET, which can take an Xbox for Windows.
        private static readonly bool hasTextInput = PlatformInfo.MonoGamePlatform
            is MonoGamePlatform.Windows or MonoGamePlatform.DesktopGL or MonoGamePlatform.DesktopVK;

        private readonly StringBuilder typedText = new(); // Since the last update

        private void ListenForText()
        {
            if (hasTextInput && game?.Window != null)
            {
                AddTextInput();
            }
        }

        private void StopListeningForText()
        {
            if (hasTextInput && game?.Window != null)
            {
                RemoveTextInput();
            }
        }

        // MonoGame for phones doesn't have this event, and a method that mentions it can't even be called there.
        // So these have to stay methods of their own.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void AddTextInput() => game.Window.TextInput += OnTextInput;

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void RemoveTextInput() => game.Window.TextInput -= OnTextInput;

        private void OnTextInput(object sender, TextInputEventArgs e)
        {
            // Backspace, Enter, Ctrl+C etc. also come through here, but are handled as keys.
            // Halves of emoji would each count as a character, so they can't be typed.
            if (!char.IsControl(e.Character) && !char.IsSurrogate(e.Character))
            {
                typedText.Append(e.Character);
            }
        }

        private async Task HandleTextInputAsync(UIWindow eventLockedWindow)
        {
            if (typedText.Length == 0)
            {
                return;
            }

            var uiEvent = new UITextInputEvent { Text = typedText.ToString() };
            typedText.Clear();

            // Windows sends a space for Ctrl+Space. Ctrl+Alt is AltGr, which does type.
            var keys = new UIKeyEvent(InputManager.Keyboard.KeyboardState);
            if (!keys.Ctrl || keys.Alt)
            {
                await DispatchEventAsync(eventLockedWindow, null, uiWindow => uiWindow.HandleTextInputAsync(uiWindow, uiEvent));
            }
        }

        /// <summary>Whether keys are being used for typing, so they shouldn't do anything else.</summary>
        public bool IsEditingText => uiWindows.Values.Any(w => w.FocusedComponent is TextEntryControl control && control.HasFocus.Value);
    }
}
