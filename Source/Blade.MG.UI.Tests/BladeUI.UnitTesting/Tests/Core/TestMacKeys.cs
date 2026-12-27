using Blade.MG.UI.Controls;
using Blade.MG.UI.Events;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;

namespace BladeUI.UnitTesting.Tests.Core
{
    /// <summary>On a Mac shortcuts use Cmd, which MonoGame calls the Windows key.</summary>
    [TestClass]
    public class TestMacKeys
    {
        [TestCleanup]
        public void BackToThisComputer() => UIKeyEvent.IsMac = false;

        [TestMethod]
        public void Cmd_IsCtrl_OnlyOnAMac()
        {
            var cmd = new KeyboardState(Keys.LeftWindows, Keys.S);
            UIKeyEvent.IsMac = false;
            Assert.IsFalse(new UIKeyEvent(cmd).Ctrl);
            Assert.AreEqual("Ctrl", UIKeyEvent.CtrlName);

            UIKeyEvent.IsMac = true;
            Assert.IsTrue(new UIKeyEvent(cmd).Ctrl);
            Assert.IsTrue(new UIKeyEvent(new KeyboardState(Keys.RightControl)).Ctrl);
            Assert.IsFalse(new UIKeyEvent(new KeyboardState(Keys.S)).Ctrl);
            Assert.AreEqual("Cmd", UIKeyEvent.CtrlName);
        }

        [TestMethod]
        public void Arrows_GoToTheEnds_WithCmd_AndByWord_WithOption()
        {
            var textBox = new TextBox { Text = "one two" };
            textBox.HasFocus.Value = true;
            int After(Keys key, params Keys[] holding)
            {
                textBox.HandleKeyPressAsync(null, new UIKeyEvent(new KeyboardState(holding)) { Key = key }).GetAwaiter().GetResult();
                return textBox.CursorPosition;
            }

            UIKeyEvent.IsMac = true;
            Assert.AreEqual(7, After(Keys.Right, Keys.LeftWindows));
            Assert.AreEqual(4, After(Keys.Left, Keys.LeftAlt));
            Assert.AreEqual(0, After(Keys.Left, Keys.LeftWindows));

            UIKeyEvent.IsMac = false;
            Assert.AreEqual(3, After(Keys.Right, Keys.LeftControl));
        }
    }
}
