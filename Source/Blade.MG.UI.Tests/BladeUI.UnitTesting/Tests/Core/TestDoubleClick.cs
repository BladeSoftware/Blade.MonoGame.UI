using Blade.MG.Input;
using Blade.MG.UI;
using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace BladeUI.UnitTesting.Tests.Core
{
    /// <summary>Two quick clicks used to count as a double-click wherever they were.</summary>
    [TestClass]
    public class TestDoubleClick
    {
        private readonly FakeUIManager uiManager = new();
        private int clicks;
        private int doubleClicks;

        [TestInitialize]
        public void Show()
        {
            var ui = new EmptyUI();
            ui.AddChild(new Panel
            {
                Width = 200,
                Height = 200,
                HorizontalAlignment = HorizontalAlignmentType.Left,
                VerticalAlignment = VerticalAlignmentType.Top,
                OnActivate = (sender, uiEvent) => clicks++,
                OnMultiClick = (sender, uiEvent) => doubleClicks++
            });
            uiManager.AddUI(ui);
            uiManager.PerformLayout();

            Thread.Sleep(350); // So that a click in an earlier test isn't the first of the two
        }

        [TestCleanup]
        public void ReleaseMouse() => SetMouse(0, 0, ButtonState.Released);

        private static void SetMouse(int x, int y, ButtonState left) =>
            typeof(MouseInput).GetMethod("UpdateState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(InputManager.Mouse, new object[]
            {
                new MouseState(x, y, 0, left, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released)
            });

        private async Task ClickAsync(int x, int y)
        {
            foreach (var left in new[] { ButtonState.Released, ButtonState.Pressed, ButtonState.Released })
            {
                SetMouse(x, y, left);
                await (Task)typeof(UIManager).GetMethod("HandleMouseInputAsync", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(uiManager, new object[] { null, null, true, new GameTime() });
            }
        }

        [TestMethod]
        [DataRow(50, 50, 1)]
        [DataRow(53, 48, 1)] // The hand isn't quite still
        [DataRow(50, 82, 0)]
        [DataRow(90, 50, 0)]
        public async Task SecondClick_HasToBeNearTheFirst(int x, int y, int expected)
        {
            await ClickAsync(50, 50);
            await ClickAsync(x, y);
            Assert.AreEqual(2, clicks);
            Assert.AreEqual(expected, doubleClicks);
        }

        [TestMethod]
        public async Task DoubleClick_RightAfterAClickSomewhereElse_IsStillFound()
        {
            await ClickAsync(10, 10);
            await ClickAsync(100, 100);
            await ClickAsync(100, 100);
            Assert.AreEqual(1, doubleClicks);
        }
    }
}
