using Blade.MG.UI;
using Blade.MG.UI.Controls;
using Blade.MG.UI.Controls.Dialogs;
using Blade.MG.UI.Events;
using Blade.MG.UI.Models;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework.Input;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace BladeUI.UnitTesting.Tests.Controls
{
    /// <summary>
    /// Whatever awaits a modal must resume on the thread that runs Update() (it goes on to touch
    /// the control tree and GraphicsDevice), and must always find a non-null Result - including
    /// when the modal was dismissed with Escape.
    /// </summary>
    [TestClass]
    public class TestModalResults
    {
        private class TestModal : ModalBase { }

        private static FakeUIManager NewUIManager()
        {
            var uiManager = new FakeUIManager();
            FakeGame.Instance.Services.RemoveService(typeof(UIManager));
            FakeGame.Instance.Services.AddService(typeof(UIManager), uiManager);
            return uiManager;
        }

        private static void PressEscape(UIWindow window)
        {
            var task = window.HandleKeyPressAsync(window, new UIKeyEvent { Key = Keys.Escape });
            Assert.IsTrue(task.IsCompletedSuccessfully, "Escape handling should complete synchronously.");
        }

        [TestMethod]
        public void ShowAsync_ResumesOnTheUpdateThread()
        {
            var uiManager = NewUIManager();
            var modal = new TestModal();
            int resumedOn = -1;

            async Task Caller()
            {
                await modal.ShowAsync(FakeGame.Instance);
                resumedOn = Environment.CurrentManagedThreadId;
            }

            var caller = Caller();
            uiManager.PerformLayout();

            // Close from another thread: the caller must still resume inside Update(), here.
            var closer = new Thread(modal.CloseModal);
            closer.Start();
            closer.Join();
            Assert.IsFalse(caller.IsCompleted, "The caller must not resume before the next Update().");

            uiManager.PerformLayout();
            Assert.IsTrue(caller.IsCompletedSuccessfully);
            Assert.AreEqual(Environment.CurrentManagedThreadId, resumedOn);
        }

        [TestMethod]
        public void ShowAsync_CanBeShownAgainAfterClosing()
        {
            var uiManager = NewUIManager();
            var modal = new TestModal();

            var first = modal.ShowAsync(FakeGame.Instance);
            uiManager.PerformLayout();
            modal.CloseModal();
            uiManager.PerformLayout();
            var second = modal.ShowAsync(FakeGame.Instance);
            uiManager.PerformLayout();

            Assert.IsTrue(first.IsCompletedSuccessfully);
            Assert.IsFalse(second.IsCompleted, "The first close must not complete the second show.");

            modal.CloseModal();
            uiManager.PerformLayout();
            Assert.IsTrue(second.IsCompletedSuccessfully);
        }

        [TestMethod]
        public void ShowAsync_WithTimeout_ReturnsFalseWhenItElapses()
        {
            var uiManager = NewUIManager();
            var shown = new TestModal().ShowAsync(FakeGame.Instance, TimeSpan.FromMilliseconds(20));

            Assert.IsTrue(SpinWait.SpinUntil(() => { uiManager.PerformLayout(); return shown.IsCompleted; }, 5000));
            Assert.IsFalse(shown.Result);
        }

        [TestMethod]
        public void Escape_OnMenu_ReturnsCancelledResult()
        {
            var uiManager = NewUIManager();
            var menu = new Menu();
            MenuResult onClose = null;
            menu.OnClose = r => onClose = r;

            var shown = menu.ShowAsync(FakeGame.Instance);
            uiManager.PerformLayout();
            PressEscape(menu);
            uiManager.PerformLayout();

            Assert.IsTrue(shown.IsCompletedSuccessfully);
            Assert.IsTrue(shown.Result.Cancelled);
            Assert.IsNull(shown.Result.Id);
            Assert.AreSame(shown.Result, onClose);
        }

        [TestMethod]
        public void Escape_OnMessageDialog_ReturnsResultWithNoId()
        {
            var uiManager = NewUIManager();

            var shown = MessageDialog.OkCancelAsync(FakeGame.Instance, "Message");
            uiManager.PerformLayout();
            PressEscape(uiManager.Find<MessageDialog>());
            uiManager.PerformLayout();

            Assert.IsTrue(shown.IsCompletedSuccessfully);
            Assert.IsNotNull(shown.Result);
            Assert.IsNull(shown.Result.Id);
        }
    }
}
