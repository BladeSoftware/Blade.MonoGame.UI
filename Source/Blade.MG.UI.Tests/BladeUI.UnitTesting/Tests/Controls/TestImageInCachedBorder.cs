using Blade.MG.UI;
using Blade.MG.UI.Components;
using Blade.MG.UI.Controls;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Linq;

namespace BladeUI.UnitTesting.Tests.Controls
{
    /// <summary>
    /// An Image inside a Border (which draws its content to a texture of its own) came out tiny
    /// and in the wrong place, because it was positioned and scaled for the whole screen.
    /// </summary>
    [TestClass]
    public class TestImageInCachedBorder
    {
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Image_FillsItsPlace(bool cached)
        {
            var graphicsDevice = FakeGame.Instance.GraphicsDevice;
            using var texture = new Texture2D(graphicsDevice, 10, 10);
            texture.SetData(Enumerable.Repeat(Color.Red, 90).Concat(Enumerable.Repeat(Color.Lime, 10)).ToArray()); // Green bottom row

            var image = new Image
            {
                ImageTexture = texture,
                ImageLayout = new TextureLayout { StretchType = StretchType.Uniform },
                HorizontalAlignment = HorizontalAlignmentType.Stretch,
                VerticalAlignment = VerticalAlignmentType.Stretch,
            };
            Control host = cached ? new Border { CornerRadius = new CornerRadius(0f), BorderThickness = new Thickness(0) } : new Control();
            host.Width = 100;
            host.Height = 100;
            host.Margin = new Thickness(200, 150, 0, 0);
            host.HorizontalAlignment = HorizontalAlignmentType.Left;
            host.VerticalAlignment = VerticalAlignmentType.Top;
            host.EnableCaching = cached;
            host.Content = image;

            var uiManager = new FakeUIManager();
            var ui = new EmptyUI();
            ui.AddChild(host);
            uiManager.AddUI(ui);
            uiManager.PerformLayout();
            uiManager.PerformLayout();

            // The same size as the screen, as in a game
            var screen = graphicsDevice.PresentationParameters;
            using var renderTarget = new RenderTarget2D(graphicsDevice, screen.BackBufferWidth, screen.BackBufferHeight);
            using var spriteBatch = new SpriteBatch(graphicsDevice);
            graphicsDevice.SetRenderTarget(renderTarget);
            graphicsDevice.Clear(Color.Black);
            uiManager.Draw(spriteBatch, new GameTime(), renderTarget);
            graphicsDevice.SetRenderTarget(null);

            var pixels = new Color[renderTarget.Width * renderTarget.Height];
            renderTarget.GetData(pixels);
            Color At(int x, int y) => pixels[y * renderTarget.Width + x];

            Assert.AreEqual(Color.Red, At(210, 160), "Top left");
            Assert.AreEqual(Color.Red, At(250, 200), "Middle");
            Assert.AreEqual(Color.Lime, At(290, 247), "Bottom right");
            Assert.AreEqual(Color.Red, At(250, 150), "The top edge shouldn't have any of the bottom one");
            Assert.AreNotEqual(Color.Red, At(310, 200), "Outside");
        }
    }
}
