using Blade.MG.UI;
using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using System.Threading.Tasks;

namespace BladeUI.UnitTesting.Tests.Containers
{
    [TestClass]
    public class TestGridPadding
    {
        // Padding used to be added to the grid's size, but the children were still placed in its top left corner
        [TestMethod]
        public async Task Children_ArePlacedInsideThePadding()
        {
            var grid = new Grid
            {
                HorizontalAlignment = HorizontalAlignmentType.Left,
                VerticalAlignment = VerticalAlignmentType.Top,
                Width = 330,
                Padding = new Thickness(10, 5, 20, 7),
            };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(GridUnitType.Star, 1f) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(GridUnitType.Star, 2f) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(GridUnitType.Auto) });
            var first = new Panel { Height = 40 };
            var second = new Panel { Height = 40 };
            grid.AddChild(first, 0, 0);
            grid.AddChild(second, 1, 0);

            var ui = new EmptyUI();
            ui.AddChild(grid);
            var uiManager = new FakeUIManager();
            uiManager.AddUI(ui);
            await uiManager.PerformLayout();

            Rectangle outer = grid.FinalRect;
            Assert.AreEqual(52, outer.Height);
            Assert.AreEqual(new Rectangle(outer.X + 10, outer.Y + 5, 100, 40), first.FinalRect);
            Assert.AreEqual(new Rectangle(outer.X + 110, outer.Y + 5, 200, 40), second.FinalRect);
            Assert.AreEqual(new Rectangle(outer.X + 10, outer.Y + 5, 300, 40), grid.FinalContentRect);
        }
    }
}
