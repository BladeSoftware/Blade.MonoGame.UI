using Blade.MG.UI.Services;
using BladeUI.UnitTesting.Fakes;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BladeUI.UnitTesting.Tests.Core
{
    [TestClass]
    public class TestFallbackFonts
    {
        [TestMethod]
        public void HebrewAndArabic_HaveLetters_AndLatinStaysTheSame()
        {
            byte[] latin = Blade.MG.UI.CompiledResources.DefaultFont.Data;
            FontService.RegisterFont("without", latin);
            FontService.RegisterFont("with", latin);
            FontService.RegisterFallbackFonts("with");
            var without = FontService.GetFont("without", 18);
            var with = FontService.GetFont("with", 18);

            foreach (string text in new[] { "שלום", "مرحبا" })
            {
                Assert.AreNotEqual(without.MeasureString(text), with.MeasureString(text), text);
                Assert.AreNotEqual(with.MeasureString(text[..1]), with.MeasureString(text), text);
            }

            const string english = "Hello, World! éąß€ 123";
            Assert.AreEqual(without.MeasureString(english), with.MeasureString(english));
            Assert.AreEqual(without.LineHeight, with.LineHeight);
        }
    }
}
