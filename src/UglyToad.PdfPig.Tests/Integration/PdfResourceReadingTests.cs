namespace UglyToad.PdfPig.Tests.Integration
{
    using PdfPig.Content;
    using PdfPig.Tokens;

    public class PdfResourceReadingTests
    {
        [Fact]
        public void ReadsAPagesFontOverTheScannerItIsGiven()
        {
            var path = IntegrationHelpers.GetDocumentPath("Single Page Simple - from inkscape.pdf");

            using (var document = PdfDocument.Open(path))
            {
                var scanner = document.Structure.TokenScanner;
                var reading = PdfResourceReading.Over(scanner, document.Structure.Catalog.CatalogDictionary);

                var page = document.Structure.Catalog.Pages.GetPageNode(1).NodeDictionary;
                Assert.True(page.TryGet(NameToken.Resources, scanner, out DictionaryToken resources));
                Assert.True(resources.TryGet(NameToken.Font, scanner, out DictionaryToken fonts));
                var name = NameToken.Create(fonts.Data.Keys.First());

                reading.ResourceStore.LoadResourceDictionary(resources);
                var font = reading.ResourceStore.GetFont(name);
                reading.ResourceStore.UnloadResourceDictionary();

                Assert.NotNull(font);
                Assert.Equal(document.GetPage(1).Letters[0].FontName, font.Name.Data);
            }
        }
    }
}
