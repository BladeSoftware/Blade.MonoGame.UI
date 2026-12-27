using Blade.MG.Input;
using Blade.MG.UI;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace BladeUI.UnitTesting.Tests.Controls
{
    [TestClass]
    public class TestOnScreenKeyboard
    {
        private FakeUIManager uiManager;
        private EmptyUI ui;
        private TextBox textBox;

        [TestInitialize]
        public void ShowTextBox()
        {
            uiManager = new FakeUIManager();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
            FakeGame.Instance.Services.AddService(typeof(UIManager), uiManager);
            OnScreenKeyboard.SystemKeyboard = (title, description, text, isPassword) => throw new NotImplementedException(); // As MonoGame does here

            ui = new EmptyUI();
            textBox = new TextBox { Text = "ab", Label = "Name", MaxLength = 5, Width = 180, Height = 40 };
            ui.AddChild(textBox);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            ui.SetFocusAsync(textBox).GetAwaiter().GetResult();
        }

        [TestCleanup]
        public void LetGo()
        {
            if (Keyboard != null)
            {
                Press(Buttons.B);
            }
            Hold();
            OnScreenKeyboard.Use = OnScreenKeyboardUse.Auto;
            OnScreenKeyboard.SystemKeyboard = null;
            uiManager.Dispose();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
        }

        private OnScreenKeyboard Keyboard => uiManager.GetWindows.OfType<OnScreenKeyboard>().SingleOrDefault();
        private string FocusedKey => ((Blade.MG.UI.Controls.Button)Keyboard.FocusedComponent).Text.Value;

        private void Hold(params Buttons[] buttons)
        {
            var dPad = new GamePadDPad(
                buttons.Contains(Buttons.DPadUp) ? ButtonState.Pressed : ButtonState.Released,
                buttons.Contains(Buttons.DPadDown) ? ButtonState.Pressed : ButtonState.Released,
                buttons.Contains(Buttons.DPadLeft) ? ButtonState.Pressed : ButtonState.Released,
                buttons.Contains(Buttons.DPadRight) ? ButtonState.Pressed : ButtonState.Released);
            var state = new GamePadState(new GamePadThumbSticks(), new GamePadTriggers(), new GamePadButtons(buttons.Aggregate((Buttons)0, (all, b) => all | b)), dPad);
            typeof(Blade.MG.Input.GamePadInput).GetMethod("UpdateState", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(InputManager.GamePad(0), new object[] { Connected(state) });
            uiManager.PerformLayout();
        }

        // It's a struct, so it has to be boxed to change it
        private static GamePadState Connected(GamePadState state)
        {
            object boxed = state;
            typeof(GamePadState).GetProperty("IsConnected").SetValue(boxed, true);
            return (GamePadState)boxed;
        }

        private void Press(params Buttons[] buttons)
        {
            foreach (var button in buttons)
            {
                Hold(button);
                Hold();
            }
            uiManager.PerformLayout();
        }

        [TestMethod]
        public void GamePad_TypesAndMovesInEveryDirection()
        {
            Press(Buttons.A);
            Assert.IsNotNull(Keyboard);
            Assert.AreEqual("q", FocusedKey);

            Press(Buttons.DPadRight, Buttons.DPadDown, Buttons.A);
            Assert.AreEqual("s", FocusedKey);
            Press(Buttons.Y, Buttons.A, Buttons.A); // Shift is for one letter
            Assert.AreEqual("absSs", Keyboard.EditedText);
            Press(Buttons.A);
            Assert.AreEqual("absSs", Keyboard.EditedText, "It's full");
            Press(Buttons.X, Buttons.LeftShoulder, Buttons.X);
            Assert.AreEqual("abS", Keyboard.EditedText);
            Assert.AreEqual("ab", textBox.Text.Value, "Not until it's done");

            Press(Buttons.DPadDown, Buttons.DPadDown);
            Assert.AreEqual("&=", FocusedKey, "The nearest");
            Press(Buttons.DPadLeft);
            Assert.AreEqual("Shift", FocusedKey);
            Press(Buttons.DPadLeft);
            Assert.AreEqual("Done", FocusedKey);
            Press(Buttons.DPadDown);
            Assert.AreEqual("0", FocusedKey);

            Press(Buttons.Start);
            Assert.IsNull(Keyboard);
            Assert.AreEqual("abS", textBox.Text.Value);
            Assert.AreSame(textBox, ui.FocusedComponent, "So the gamepad carries on from there");
        }

        [TestMethod]
        public void Cancel_ChangesNothing()
        {
            Press(Buttons.A, Buttons.A, Buttons.B);
            Assert.IsNull(Keyboard);
            Assert.AreEqual("ab", textBox.Text.Value);
            Press(Buttons.A);
            Assert.IsNotNull(Keyboard, "It can be opened again");
        }

        [TestMethod]
        public void WhenItsRemoved_ItCanBeOpenedAgain()
        {
            Press(Buttons.A);
            uiManager.Clear();
            uiManager.AddUI(ui = new EmptyUI());
            ui.AddChild(textBox = new TextBox { Text = "", Width = 180, Height = 40 });
            uiManager.PerformLayout();
            ui.SetFocusAsync(textBox).GetAwaiter().GetResult();
            Press(Buttons.A);
            Assert.IsNotNull(Keyboard);
        }

        [TestMethod]
        public void SystemKeyboard_IsUsedIfThereIsOne()
        {
            string asked = null;
            OnScreenKeyboard.SystemKeyboard = async (title, description, text, isPassword) =>
            {
                asked = $"{title}: {text}";
                await Task.Delay(20).ConfigureAwait(false); // Ends on another thread
                return "from the system";
            };
            Press(Buttons.A);
            for (int i = 0; i < 100 && textBox.Text.Value == "ab"; i++)
            {
                System.Threading.Thread.Sleep(5);
                uiManager.PerformLayout();
            }
            Assert.IsNull(Keyboard);
            Assert.AreEqual("Name: ab", asked);
            Assert.AreEqual("from ", textBox.Text.Value);
        }

        [TestMethod]
        public void Tap_OpensItOnlyIfNeeded_AndDoneTakesFocusAway()
        {
            void Tap() => textBox.ActivateAsync(ui, new Blade.MG.UI.Events.UIClickEvent());
            Tap();
            uiManager.PerformLayout();
            Assert.IsNull(Keyboard, "This computer has a keyboard");

            OnScreenKeyboard.Use = OnScreenKeyboardUse.Always;
            Tap();
            Tap();
            uiManager.PerformLayout();
            Assert.IsNotNull(Keyboard, "Exactly one");
            Press(Buttons.A, Buttons.Start);
            Assert.AreEqual("abq", textBox.Text.Value);
            Assert.IsFalse(textBox.HasFocus.Value);

            OnScreenKeyboard.Use = OnScreenKeyboardUse.Never;
            ui.SetFocusAsync(textBox).GetAwaiter().GetResult();
            Press(Buttons.A);
            Assert.IsNull(Keyboard);
        }

        [TestMethod]
        public void OtherWindows_StillMoveInTabOrder()
        {
            var second = new TextBox { Text = "", Width = 180, Height = 40 };
            ui.AddChild(second);
            uiManager.PerformLayout();
            Press(Buttons.DPadDown);
            Assert.AreSame(second, ui.FocusedComponent);
            Press(Buttons.DPadLeft);
            Assert.AreSame(textBox, ui.FocusedComponent);
        }
    }
}
