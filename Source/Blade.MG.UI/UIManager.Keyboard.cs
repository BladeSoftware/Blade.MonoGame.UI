using Blade.MG.Input;
using Blade.MG.Input.Keyboards;
using Blade.MG.UI.Events;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Blade.MG.UI
{
    public partial class UIManager //: GameEntity
    {
        // How long to hold a key down before it repeats, and how often it repeats after that
        private static readonly TimeSpan RepeatKeyDelay = TimeSpan.FromMilliseconds(500);
        private static readonly TimeSpan RepeatKeyInterval = TimeSpan.FromMilliseconds(35);

        private Keys repeatKey = Keys.None;
        private DateTime repeatKeyNext = DateTime.MaxValue; // When the key that is held down repeats
        private UIKeyEvent repeatKeyEvent;

        private async Task HandleKeyboardInputAsync(UIWindow eventLockedWindow, UIComponent eventLockedControl, bool propagateEvents, GameTime gameTime)
        {
            // Handle Keyboard Input
            if (!propagateEvents)
            {
                return;
            }

            // Handle Key Press / Release
            Keys[] lastPressedKeys = InputManager.Keyboard.LastKeyboardState.GetPressedKeys();
            for (int i = 0; i < lastPressedKeys.Count(); i++)
            {
                Keys key = lastPressedKeys[i];

                // If the Key was Down on the last check and now it's Up, then the user has released it
                if (!InputManager.Keyboard.IsKeyDown(key))
                {
                    var uiEvent = new UIKeyEvent(InputManager.Keyboard.KeyboardState) { Key = key, KeyChar = KeyboardMapping.Keyboard.GetChar(key, InputManager.Keyboard.KeyboardState), IsTextSentSeparately = hasTextInput };

                    await DispatchEventAsync(eventLockedWindow, null, async (uiWindow) => { await uiWindow.HandleKeyUpAsync(uiWindow, uiEvent); });

                    if (key == repeatKey)
                    {
                        repeatKey = Keys.None;
                    }
                }

            }

            Keys[] pressedKeys = InputManager.Keyboard.KeyboardState.GetPressedKeys();
            for (int i = 0; i < pressedKeys.Count(); i++)
            {
                Keys key = pressedKeys[i];
                //System.Diagnostics.Debug.WriteLine("Key : " + key.ToString());

                // If the Key was Up on the last check and now it's Down, then the user has pressed it
                if (!InputManager.Keyboard.LastKeyboardState.IsKeyDown(key))
                {

                    var uiEvent = new UIKeyEvent(InputManager.Keyboard.KeyboardState) { Key = key, KeyChar = KeyboardMapping.Keyboard.GetChar(key, InputManager.Keyboard.KeyboardState), IsTextSentSeparately = hasTextInput };
                    await DispatchEventAsync(eventLockedWindow, null, async (uiWindow) => { await uiWindow.HandleKeyDownAsync(uiWindow, uiEvent); });

                    repeatKey = key;
                    repeatKeyNext = DateTime.Now + RepeatKeyDelay;
                    repeatKeyEvent = uiEvent;

                    uiEvent.Handled = false;

                    await DispatchEventAsync(eventLockedWindow, null, async (uiWindow) => { await uiWindow.HandleKeyPressAsync(uiWindow, uiEvent); });

                    // Handle Special Keys
                    if (key == Keys.Tab && !uiEvent.Handled)
                    {
                        bool shiftHeld = InputManager.Keyboard.IsKeyDown(Keys.LeftShift) || InputManager.Keyboard.IsKeyDown(Keys.RightShift);

                        if (shiftHeld)
                        {
                            await DispatchEventAsync(eventLockedWindow, null, async (uiWindow) => { await uiWindow.HandleTabPrevious(); });
                        }
                        else
                        {
                            await DispatchEventAsync(eventLockedWindow, null, async (uiWindow) => { await uiWindow.HandleTabNext(); });
                        }
                    }

                    // Enter/Space activates whichever control currently has focus - calls
                    // ActivateAsync directly on it, same technique as UIManager.GamePad.cs's
                    // A-button handling (see its comment for why this bypasses hit-test dispatch
                    // entirely rather than synthesizing a fake click). Gated on !uiEvent.Handled
                    // so it never fires while a focused TextBox/ComboBox edit box has already
                    // consumed the key (e.g. inserting a literal space, or its own Enter
                    // handling - see TextBox.HandleKeyAsync).
                    if ((key == Keys.Enter || key == Keys.Space) && !uiEvent.Handled)
                    {
                        UIComponent focused = GetFocusedComponent(eventLockedWindow);
                        if (focused is UIComponentEvents focusedEvents)
                        {
                            Point center = focused.FinalRect.Center;
                            var uiActivateEvent = new UIClickEvent { X = center.X, Y = center.Y };

                            await focusedEvents.ActivateAsync(focused.ParentWindow, uiActivateEvent);
                        }
                    }

                }

            }

            // Handle Repeated KeyPress event if user holds the key down
            if (repeatKey != Keys.None)
            {
                DateTime now = DateTime.Now;
                if (now >= repeatKeyNext)
                {
                    // Count from when it was due, so that the rate doesn't depend on the frame rate. Skip repeats that were missed
                    repeatKeyNext += RepeatKeyInterval;
                    if (repeatKeyNext < now)
                    {
                        repeatKeyNext = now;
                    }

                    repeatKeyEvent.Handled = false;
                    repeatKeyEvent.IsRepeat = true;
                    await DispatchEventAsync(eventLockedWindow, null, async (uiWindow) => { await uiWindow.HandleKeyPressAsync(uiWindow, repeatKeyEvent); });
                }
            }
        }

    }
}
