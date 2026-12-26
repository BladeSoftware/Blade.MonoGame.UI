using Blade.MG.UI;
using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BladeUI.UnitTesting.Tests.Controls
{
    /// <summary>
    /// Text in the middle or at the bottom of a label was positioned as if it had one line, so any
    /// more lines were below the label, and cut off.
    /// </summary>
    [TestClass]
    public class TestLabelWithSeveralLines
    {
        // The space above and below the text
        private static (int Above, int Below) Spaces(string text, VerticalAlignmentType alignment)
        {
            var label = new Label
            {
                Text = text,
                Height = 100,
                HorizontalAlignment = HorizontalAlignmentType.Left,
                VerticalAlignment = VerticalAlignmentType.Top,
                VerticalTextAlignment = alignment
            };

            var uiManager = new FakeUIManager();
            var ui = new EmptyUI();
            ui.AddChild(label);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();

            var graphicsDevice = FakeGame.Instance.GraphicsDevice;
            var screen = graphicsDevice.PresentationParameters;
            using var renderTarget = new RenderTarget2D(graphicsDevice, screen.BackBufferWidth, screen.BackBufferHeight);
            using var spriteBatch = new SpriteBatch(graphicsDevice);
            graphicsDevice.SetRenderTarget(renderTarget);
            uiManager.Draw(spriteBatch, new GameTime(), renderTarget);
            graphicsDevice.SetRenderTarget(null);

            var bounds = label.GetFinalRect();
            return (label.TextRect.Top - bounds.Top, bounds.Bottom - label.TextRect.Bottom);
        }

        [TestMethod]
        public void CenteredText_HasTheSameSpaceAboveAndBelow_AsOneLine()
        {
            var one = Spaces("One", VerticalAlignmentType.Center);
            var three = Spaces("One\nTwo\nThree", VerticalAlignmentType.Center);

            Assert.IsTrue(three.Above < one.Above, "Starts higher");
            Assert.AreEqual(one.Above - one.Below, three.Above - three.Below, 4);
        }

        [TestMethod]
        public void TextAtTheBottom_EndsThere() =>
            Assert.AreEqual(Spaces("One", VerticalAlignmentType.Bottom).Below, Spaces("One\nTwo", VerticalAlignmentType.Bottom).Below, 4);
    }
}
