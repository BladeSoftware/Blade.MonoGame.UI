using Blade.MG.Input;
using Blade.MG.UI;
using Blade.MG.UI.Common;
using Blade.MG.UI.Components;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using System.Reflection;
using System.Threading;

namespace BladeUI.UnitTesting.Tests.Core
{
    [TestClass]
    public class TestFpsUI
    {
        private FakeUIManager uiManager;

        private void Keyboard(params Keys[] down)
        {
            typeof(Blade.MG.Input.KeyboardInput).GetMethod("UpdateState", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(InputManager.Keyboard, new object[] { new KeyboardState(down) });
            uiManager.PerformLayout();
        }

        [TestMethod]
        public void HoldingTheKey_TogglesOnce_AndPressingItAgainTogglesBack()
        {
            uiManager = new FakeUIManager();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
            FakeGame.Instance.Services.AddService(typeof(UIManager), uiManager);
            bool hitBoxes = UIManager.RenderControlHitBoxes;

            try
            {
                var ui = new FpsUI();
                uiManager.AddUI(ui);
                Keyboard();
                Assert.AreNotEqual(Visibility.Visible, ui.Visible.Value);

                Keyboard(Keys.OemTilde);
                Assert.AreEqual(Visibility.Visible, ui.Visible.Value);

                Thread.Sleep(550); // Until the key repeats
                for (int i = 0; i < 3; i++)
                {
                    Keyboard(Keys.OemTilde);
                    Assert.AreEqual(Visibility.Visible, ui.Visible.Value);
                }

                Keyboard();
                Keyboard(Keys.OemTilde);
                Assert.AreNotEqual(Visibility.Visible, ui.Visible.Value);
            }
            finally
            {
                Keyboard();
                UIManager.RenderControlHitBoxes = hitBoxes;
                uiManager.Dispose();
                FakeGame.Instance.Services.RemoveService(typeof(UIManager));
            }
        }
    }
}
