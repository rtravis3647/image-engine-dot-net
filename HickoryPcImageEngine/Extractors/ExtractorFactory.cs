using System.IO;

namespace HickoryPc.ImageEngine.Extractors
{
    static class ExtractorFactory
    {
        public static FileExtractor Get(string fileToExtract)
        {
            FileInfo fInfo = new FileInfo(fileToExtract);
            if (!fInfo.Exists) { throw new ImageExtractionException("Invalid file to extract"); }

            switch (fInfo.Extension.ToLower())
            {
                case ".tiff":
                case ".tif":
                    return new TiffExtractor(fileToExtract);
                case ".pdf":
                    return new PdfExtractor(fileToExtract);
                default:
                    throw new ImageExtractionException("Invalid Extractor Type");
            }
        }
    }
}
