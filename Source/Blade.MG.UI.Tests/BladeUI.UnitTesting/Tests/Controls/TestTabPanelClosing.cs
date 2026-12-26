using Blade.MG.UI;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BladeUI.UnitTesting.Tests.Controls
{
    [TestClass]
    public class TestTabPanelClosing
    {
        private class Page : Panel
        {
            public int Disposed;
            public override void Dispose() { Disposed++; base.Dispose(); }
        }

        private FakeUIManager uiManager;
        private EmptyUI ui;
        private TabPanel tabs;
        private Page a, b, c;

        [TestInitialize]
        public void Setup()
        {
            uiManager = new FakeUIManager();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
            FakeGame.Instance.Services.AddService(typeof(UIManager), uiManager);

            ui = new EmptyUI();
            tabs = new TabPanel();
            ui.AddChild(tabs);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();

            tabs.AddTab(a = new Page(), "A", id: "a");
            tabs.AddTab(b = new Page(), "B", id: "b");
            tabs.AddTab(c = new Page(), "C", id: "c");
            tabs.SetActiveTab(b);
            uiManager.PerformLayout();
        }

        private UIComponent[] Open => tabs.TabPages.Select(p => p.Content).ToArray();

        [TestMethod]
        public void CloseTab_RemovesTheTab_ActivatesItsNeighbour_AndReportsIt()
        {
            var closed = new List<UIComponent>();
            tabs.OnTabClosed = closed.Add;

            tabs.CloseTab(b);
            uiManager.PerformLayout();

            CollectionAssert.AreEqual(new UIComponent[] { a, c }, Open);
            Assert.AreSame(a, tabs.SelectedPage);
            CollectionAssert.AreEqual(new UIComponent[] { b }, closed);
        }

        [TestMethod]
        public void CloseTab_ById_ClosesTheWholeTab()
        {
            tabs.CloseTab("b");
            uiManager.PerformLayout();
            CollectionAssert.AreEqual(new UIComponent[] { a, c }, Open);
        }

        [TestMethod]
        public void ClosingEveryTabInOneFrame_LeavesNothingSelected()
        {
            tabs.CloseTab(b);
            tabs.CloseTab(a);
            tabs.CloseTab(c);
            uiManager.PerformLayout();

            Assert.AreEqual(0, Open.Length);
            Assert.IsNull(tabs.SelectedPage);
        }

        [TestMethod]
        public async Task RequestCloseTab_CanBeVetoed()
        {
            tabs.OnTabClosingAsync = page => Task.FromResult(page != b);

            Assert.IsFalse(await tabs.RequestCloseTabAsync(b));
            Assert.IsTrue(await tabs.RequestCloseTabAsync(c));
            uiManager.PerformLayout();

            CollectionAssert.AreEqual(new UIComponent[] { a, b }, Open);
        }

        [TestMethod]
        public void SetTabHeader_ChangesTheHeader()
        {
            tabs.SetTabHeader(b, "B *");
            Assert.AreEqual("B *", tabs.TabPages.Single(p => p.Content == b).Header);
        }

        [TestMethod]
        public void DisposingTheWindow_DisposesActiveAndInactivePagesOnce()
        {
            ui.Dispose();
            Assert.AreEqual("1,1,1", $"{a.Disposed},{b.Disposed},{c.Disposed}");
        }

        [TestMethod]
        public void TabPanelInsideATab_KeepsItsOwnTabs()
        {
            // Everything inside a tab inherits the outer panel's DataContext
            var page = new Page();
            var outer = new TabPanel();
            outer.AddTab(page, "Outer");
            ui.AddChild(outer);
            uiManager.PerformLayout();

            var inner = new TabPanel();
            page.AddChild(inner);
            inner.AddTab(new Page(), "Inner");

            Assert.AreEqual("Outer", string.Join(",", outer.TabPages.Select(p => p.Header)));
            Assert.AreEqual("Inner", string.Join(",", inner.TabPages.Select(p => p.Header)));
        }

        [TestMethod]
        public void TabsAddedBeforeThePanelIsShown_StillGetHeaders()
        {
            // As when loading a saved design: the tree is built first, then attached to a window
            Page first = new Page(), second = new Page();
            var panel = new TabPanel();
            panel.AddTab(first, "First");
            panel.AddTab(second, "Second", setAsActiveTab: true);

            ui.AddChild(panel);
            uiManager.PerformLayout();

            Assert.AreSame(second, panel.SelectedPage);
            Assert.IsNotNull(panel.SelectedHeader?.Parent);
            panel.SetActiveTab(first);
            Assert.IsNotNull(panel.SelectedHeader?.Parent);
        }
    }
}
