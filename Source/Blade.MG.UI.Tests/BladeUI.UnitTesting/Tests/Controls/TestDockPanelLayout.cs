using Blade.MG.UI;
using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using System.Linq;

namespace BladeUI.UnitTesting.Tests.Controls
{
    /// <summary>
    /// Space was left for the splitters of hidden panels, and the left and right panels started
    /// under the top splitter instead of below it.
    /// </summary>
    [TestClass]
    public class TestDockPanelLayout
    {
        private const int Splitter = 8;

        private readonly FakeUIManager uiManager = new();

        private DockPanel Create(bool inset, bool left, bool right, bool top, bool bottom)
        {
            var dock = new DockPanel
            {
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Stretch,
                InsetLeftRightPanels = inset,
                SplitterThickness = Splitter,
                LeftWidth = 100,
                RightWidth = 110,
                TopHeight = 50,
                BottomHeight = 60,
                IsLeftPanelVisible = left,
                IsRightPanelVisible = right,
                IsTopPanelVisible = top,
                IsBottomPanelVisible = bottom
            };

            var ui = new EmptyUI();
            ui.AddChild(dock);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            return dock;
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void OnlyTheCenter_FillsEverything(bool inset)
        {
            var dock = Create(inset, false, false, false, false);
            Assert.AreEqual(dock.FinalRect, dock.CenterPanel.FinalRect);
        }

        // Every combination: the visible panels and splitters cover it all, without overlapping
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void VisiblePanelsAndSplitters_FitTogether(bool inset)
        {
            for (int i = 0; i < 16; i++)
            {
                var dock = Create(inset, (i & 1) != 0, (i & 2) != 0, (i & 4) != 0, (i & 8) != 0);
                var visible = dock.Children.Where(c => c.Visible.Value == Visibility.Visible).ToList();
                var rects = visible.Select(c => c.FinalRect).ToList();

                Assert.AreEqual(dock.FinalRect.Width * dock.FinalRect.Height, rects.Sum(r => r.Width * r.Height), $"Combination {i}");
                for (int a = 0; a < rects.Count; a++)
                {
                    Assert.IsTrue(dock.FinalRect.Contains(rects[a]), $"Combination {i}");
                    for (int b = a + 1; b < rects.Count; b++)
                    {
                        Assert.IsFalse(rects[a].Intersects(rects[b]), $"Combination {i}: {rects[a]} and {rects[b]}");
                    }
                }
            }
        }

        [TestMethod]
        public void HidingAndShowingAPanel_TakesItsSplitterAlong()
        {
            var dock = Create(true, true, false, false, false);
            var bounds = dock.FinalRect;
            Assert.AreEqual(bounds.Left + 100 + Splitter, dock.CenterPanel.FinalRect.Left);

            dock.IsLeftPanelVisible = false;
            uiManager.PerformLayout();
            Assert.AreEqual(bounds, dock.CenterPanel.FinalRect);

            dock.IsLeftPanelVisible = true;
            uiManager.PerformLayout();
            Assert.AreEqual(bounds.Left + 100 + Splitter, dock.CenterPanel.FinalRect.Left);
        }
    }
}
