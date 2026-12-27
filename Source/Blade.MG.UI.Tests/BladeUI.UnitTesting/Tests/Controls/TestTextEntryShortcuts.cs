using Blade.MG.UI.Controls;
using Blade.MG.UI.Events;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using System.Threading.Tasks;

namespace BladeUI.UnitTesting.Tests.Controls
{
    /// <summary>
    /// Ctrl+S and the like used to type the letter into whichever text box had focus.
    /// </summary>
    [TestClass]
    public class TestTextEntryShortcuts
    {
        [TestMethod]
        [DataRow(false, false, "s", DisplayName = "Plain key types")]
        [DataRow(true, false, "", DisplayName = "Ctrl is a shortcut, left for the app to handle")]
        [DataRow(true, true, "s", DisplayName = "AltGr (Ctrl+Alt) types")]
        public async Task KeyWithModifiers(bool ctrl, bool alt, string expectedText)
        {
            var uiManager = new FakeUIManager();
            var ui = new EmptyUI();
            var textBox = new TextBox { Text = "", Width = 180, Height = 40 };
            ui.AddChild(textBox);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            await ui.SetFocusAsync(textBox);

            var key = new UIKeyEvent { Key = Keys.S, KeyChar = "s", Ctrl = ctrl, Alt = alt };
            await textBox.HandleKeyPressAsync(ui, key);

            Assert.AreEqual(expectedText, textBox.Text.Value);
            if (ctrl && !alt)
            {
                Assert.IsFalse(key.Handled);
            }
        }

        [TestMethod]
        public async Task ClickingAnotherTextBox_TakesFocusFromInsideThePreviousControl()
        {
            var uiManager = new FakeUIManager();
            var ui = new EmptyUI();
            var inner = new TextBox { Text = "inner", Width = 180, Height = 40 };
            var node = new Border { Content = inner }; // Like a tree node with its rename box
            var other = new TextBox { Text = "", Width = 180, Height = 40 };
            ui.AddChild(node);
            ui.AddChild(other);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();

            await ui.SetFocusAsync(node);
            Assert.IsTrue(inner.HasFocus.Value);

            // As when the mouse is pressed: the text box locks events to itself, then gets focus
            var centre = other.FinalRect.Center;
            await other.HandleMouseDownEventAsync(ui, new UIMouseDownEvent { X = centre.X, Y = centre.Y, PrimaryButton = new Blade.MG.Input.Button(ButtonState.Pressed, ButtonState.Released) });
            Assert.AreSame(other, ui.EventLockedControl);
            await ui.SetFocusAsync(other);

            Assert.IsFalse(inner.HasFocus.Value);
            Assert.IsTrue(other.HasFocus.Value);
        }

        [TestMethod]
        public async Task HiddenTextBox_LeavesKeysAlone()
        {
            var uiManager = new FakeUIManager();
            var ui = new EmptyUI();
            var textBox = new TextBox { Text = "", Width = 180, Height = 40 };
            var parent = new Border { Content = textBox };
            ui.AddChild(parent);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            await ui.SetFocusAsync(textBox);
            parent.Visible.Value = Blade.MG.UI.Components.Visibility.Collapsed;

            var key = new UIKeyEvent { Key = Keys.S, KeyChar = "s" };
            await textBox.HandleKeyPressAsync(ui, key);

            Assert.AreEqual("", textBox.Text.Value);
            Assert.IsFalse(key.Handled);
        }
    }
}
