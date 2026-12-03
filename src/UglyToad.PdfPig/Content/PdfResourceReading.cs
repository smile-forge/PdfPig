namespace UglyToad.PdfPig.Content
{
    using System;
    using Core;
    using Filters;
    using Fonts.SystemFonts;
    using Graphics;
    using Parser;
    using PdfFonts;
    using PdfFonts.Cmap;
    using PdfFonts.Parser;
    using PdfFonts.Parser.Handlers;
    using PdfFonts.Parser.Parts;
    using Tokenization.Scanner;
    using Tokens;

    /// <summary>
    /// What PdfPig reads a page's resources and content with — the resource store, with the font handlers behind it, and the page
    /// content parser — made over objects the caller serves rather than over a file PdfPig opened: for a document held in some other
    /// form than a file, whose objects a scanner of the caller's own hands over. A page factory is given the same set for a document
    /// PdfPig opened.
    /// </summary>
    public sealed class PdfResourceReading
    {
        /// <summary>The objects the resources are read from.</summary>
        public IPdfTokenScanner Scanner { get; }

        /// <summary>The resources loaded for what is being read, and the fonts, colour spaces, shadings and pictures they name.</summary>
        public IResourceStore ResourceStore { get; }

        /// <summary>The filters a stream's data is unpacked through.</summary>
        public ILookupFilterProvider FilterProvider { get; }

        /// <summary>What reads a content stream into the operations it holds.</summary>
        public IPageContentParser PageContentParser { get; }

        /// <summary>How leniently the objects are read.</summary>
        public ParsingOptions ParsingOptions { get; }

        private PdfResourceReading(IPdfTokenScanner scanner, IResourceStore resourceStore, ILookupFilterProvider filterProvider,
            IPageContentParser pageContentParser, ParsingOptions parsingOptions)
        {
            Scanner = scanner;
            ResourceStore = resourceStore;
            FilterProvider = filterProvider;
            PageContentParser = pageContentParser;
            ParsingOptions = parsingOptions;
        }

        /// <summary>
        /// Resources read from the objects <paramref name="scanner"/> serves, whose catalog is <paramref name="catalog"/> — what the
        /// document's optional content is read from — as <paramref name="parsingOptions"/> say, their streams unpacked through its
        /// filters as a document PdfPig opened would unpack them.
        /// </summary>
        public static PdfResourceReading Over(IPdfTokenScanner scanner, DictionaryToken catalog, ParsingOptions? parsingOptions = null)
        {
            if (scanner is null) throw new ArgumentNullException(nameof(scanner));
            if (catalog is null) throw new ArgumentNullException(nameof(catalog));

            var options = parsingOptions ?? new ParsingOptions();
            var filterProvider = new FilterProviderWithLookup(options.FilterProvider ?? DefaultFilterProvider.Instance);
            var stackDepthGuard = new StackDepthGuard(options.MaxStackDepth);

            var cidFontFactory = new CidFontFactory(options.Logger, scanner, filterProvider);
            var encodingReader = new EncodingReader(scanner, options);
            var cmapCache = new CMapLocalCache(filterProvider, scanner, stackDepthGuard);

            var type0Handler = new Type0FontHandler(cidFontFactory, scanner, cmapCache, stackDepthGuard, options);
            var type1Handler = new Type1FontHandler(scanner, filterProvider, encodingReader, cmapCache, stackDepthGuard, options.UseLenientParsing);
            var trueTypeHandler = new TrueTypeFontHandler(options.Logger, scanner, filterProvider, encodingReader, cmapCache, SystemFontFinder.Instance, type1Handler);

            var fontFactory = new FontFactory(options.Logger, type0Handler, trueTypeHandler, type1Handler,
                new Type3FontHandler(scanner, encodingReader, cmapCache));

            var resourceStore = new ResourceStore(scanner, fontFactory, filterProvider, catalog, options);
            var contentParser = new PageContentParser(ReflectionGraphicsStateOperationFactory.Instance, stackDepthGuard, options.UseLenientParsing);

            return new PdfResourceReading(scanner, resourceStore, filterProvider, contentParser, options);
        }
    }
}
