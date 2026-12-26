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
    }
}
