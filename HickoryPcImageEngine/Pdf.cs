using HickoryPc.ImageEngine.Extractors;
using System.Collections.Generic;
using System.Drawing;


namespace HickoryPc.ImageEngine
{

    public class Pdf : MultipleImageFile
    {
        private int _pageCount = 0;
        public override int PageCount
        {
            get
            {
                return _pageCount;
            }

            protected set
            {
                _pageCount = value;
            }
        }

        public Pdf(string fileName, Microsoft.Extensions.Logging.ILogger<MultipleImageFile>? logger = null)
            : base(fileName, logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<MultipleImageFile>.Instance)
        {
            _pageCount = PdfExtractor.CountPages(fileName);
        }

        public override BitmapBytes GetPage(int pageNumber)
        {
            using (PdfExtractor xt = new PdfExtractor(File))
            {
                List<string> extractedPages = xt.ExtractPages(pageNumber, pageNumber);
                return new BitmapBytes(new Bitmap(extractedPages[0]));
            }
        }

        public override void Dispose()
        {

        }


    }
}
