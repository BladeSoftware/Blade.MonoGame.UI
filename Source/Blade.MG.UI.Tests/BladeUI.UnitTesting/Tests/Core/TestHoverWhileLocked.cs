using Blade.MG.Input;
using Blade.MG.UI;
using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using Blade.MG.UI.Events;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Button = Blade.MG.UI.Controls.Button;

namespace BladeUI.UnitTesting.Tests.Core
{
    /// <summary>
    /// Pressing the mouse on some controls locks events to them until it's released, so that dragging
    /// carries on outside them. Whatever the mouse was over must still notice that it left.
    /// </summary>
    [TestClass]
    public class TestHoverWhileLocked
    {
        private static readonly Point outside = new(700, 500);

        /// <summary>Locks events while the button is down, whatever it was pressed on inside it.</summary>
        private class DragBox : Border
        {
            public override Task HandleMouseDownEventAsync(UIWindow uiWindow, UIMouseDownEvent uiEvent)
            {
                LockEventsToControl(uiWindow, this);
                uiEvent.Handled = true;
                return Task.CompletedTask;
            }

            public override Task HandleMouseUpEventAsync(UIWindow uiWindow, UIMouseUpEvent uiEvent)
            {
                UnlockEventsFromControl(uiWindow, this);
                return Task.CompletedTask;
            }
        }

        private FakeUIManager uiManager;
        private EmptyUI ui;

        private void Show(UIComponent control)
        {
            uiManager = new FakeUIManager();
            ui = new EmptyUI();
            ui.AddChild(control);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            uiManager.PerformLayout();
            Mouse(outside);
        }

        // One frame with real input
        private void Mouse(Point position, bool pressed = false)
        {
            typeof(MouseInput).GetMethod("UpdateState", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(InputManager.Mouse, new object[]
            {
                new MouseState(position.X, position.Y, 0, pressed ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released)
            });
            uiManager.PerformLayout();
        }

        [TestCleanup]
        public void ReleaseMouse() => Mouse(outside);

        private static IEnumerable<UIComponent> WithAllInside(UIComponent control)
        {
            var inside = control.PrivateControls.Append((control as Control)?.Content).Concat((control as Container)?.Children ?? Enumerable.Empty<UIComponent>());
            return inside.Where(c => c != null).SelectMany(WithAllInside).Prepend(control);
        }

        private static string Hovered(UIComponent control) =>
            string.Join(", ", WithAllInside(control).Where(c => c.MouseHover.Value).Select(c => c.GetType().Name));

        [TestMethod]
        public void TextBox_AfterDraggingOutOfIt_IsNotHoveredAnywhereInside()
        {
            var textBox = new TextBox { Text = "some text", Width = 180, Height = 40 };
            Show(textBox);
            var centre = textBox.GetFinalRect().Center;

            Mouse(centre);
            string during = Hovered(textBox);
            Assert.AreNotEqual("", during);

            Mouse(centre, true);
            Assert.AreSame(textBox, ui.EventLockedControl);
            Mouse(outside, true);
            Assert.AreEqual("", Hovered(textBox), $"While dragging. Before: {during}");
            Mouse(outside);
            Mouse(outside);
            Assert.AreEqual("", Hovered(textBox), $"Afterwards. Before: {during}");
        }

        [TestMethod]
        public void ControlInsideTheLockedOne_IsLeftWhileDragging()
        {
            var inner = new Panel { Width = 50, Height = 50, HorizontalAlignment = HorizontalAlignmentType.Left, VerticalAlignment = VerticalAlignmentType.Top };
            var box = new DragBox { Content = inner, Width = 200, Height = 100 };
            Show(box);
            var centre = inner.GetFinalRect().Center;

            Mouse(centre);
            Assert.IsTrue(inner.MouseHover.Value);
            Mouse(centre, true);
            Assert.AreSame(box, ui.EventLockedControl);
            Assert.IsTrue(inner.MouseHover.Value);
            Mouse(outside, true);
            Assert.IsFalse(inner.MouseHover.Value);
            Mouse(outside);
            Mouse(outside);
            Assert.AreEqual("", Hovered(box));
            Assert.AreEqual(0, uiManager.HoverIterator.Count());
        }

        [TestMethod]
        public void OtherControls_AreNotHoveredWhileDraggingOverThem()
        {
            var box = new DragBox { Width = 200, Height = 100 };
            var other = new Button { Text = "other", Width = 100, Height = 40 };
            var panel = new StackPanel { Orientation = Orientation.Vertical };
            panel.AddChild(box);
            panel.AddChild(other);
            Show(panel);
            var centre = box.GetFinalRect().Center;

            Mouse(centre);
            Mouse(centre, true);
            Mouse(other.GetFinalRect().Center, true);
            Assert.AreEqual("", Hovered(other));
            Mouse(other.GetFinalRect().Center);
            Mouse(other.GetFinalRect().Center);
            Assert.IsTrue(other.MouseHover.Value, "The drag is over");
            Assert.AreEqual("", Hovered(box));
        }

        [TestMethod]
        public void RemovedControl_DoesNotStopTheMouseFromWorking()
        {
            var first = new Button { Text = "first", Width = 100, Height = 40 };
            var second = new Button { Text = "second", Width = 100, Height = 40 };
            var panel = new StackPanel { Orientation = Orientation.Vertical };
            panel.AddChild(first);
            panel.AddChild(second);
            Show(panel);

            Mouse(first.GetFinalRect().Center);
            Assert.IsTrue(first.MouseHover.Value);
            panel.RemoveChild(first);
            Mouse(outside);
            Mouse(second.GetFinalRect().Center);
            Assert.IsTrue(second.MouseHover.Value);
        }
    }
}
