using Ghostscript.NET;
using Ghostscript.NET.Rasterizer;
using HickoryPc.ImageEngine.IO;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace HickoryPc.ImageEngine.Extractors
{
    public class PdfExtractor : FileExtractor, IDisposable
    {
        private Pdf _pdf = null;


        private GhostscriptVersionInfo _gs;


        private GhostscriptRasterizer _rasterizer = new GhostscriptRasterizer();

        public PdfExtractor(string imageFile) : base(imageFile) { Initialize(); }
        public PdfExtractor(Pdf pdf) : base(pdf.File.FullName) { Initialize(); }
        public PdfExtractor(FileInfo imageFile) : base(imageFile) { Initialize(); }

        private void Initialize()
        {
            if (_file.Extension.ToLower() != ".pdf") { throw new ImageExtractionException("Invalid PDF"); }
            _gs = GetGS();
            _pdf = new Pdf(_file.FullName);
            _rasterizer.Open(_pdf.File.FullName, _gs, true);
            TotalPages = _rasterizer.PageCount;
        }

        private static GhostscriptVersionInfo GetGS()
        {
            if (Environment.Is64BitProcess)
            {
                return new GhostscriptVersionInfo(AppDomain.CurrentDomain.BaseDirectory + "\\x64\\gsdll64.dll");
            }
            else
            {
                return new GhostscriptVersionInfo(AppDomain.CurrentDomain.BaseDirectory + "\\x86\\gsdll32.dll");
            }
        }

        public static int CountPages(string pdf)
        {
            var gs = GetGS();
            using (var rasterizer = new GhostscriptRasterizer())
            {
                rasterizer.Open(pdf, gs, true);
                var count = rasterizer.PageCount;
                rasterizer.Close();
                return count;
            }
        }

        public override void Dispose()
        {
            _rasterizer.Close();
            _rasterizer.Dispose();
        }

        override protected void SetTotalPages() { TotalPages = _pdf.PageCount; }

        /// <summary>
        /// Performs the actual extraction. Should call
        /// </summary>
        /// <param name="StartPage"></param>
        /// <param name="lastPage"></param>
        /// <returns></returns>
        override protected List<string> DoPageExtraction(int startPage, int lastPage)
        {

            string outputPath = String.Format("{0}\\{1}", FileHelper.TempDir, _file.Name.Replace(_file.Extension, ""));
            Directory.CreateDirectory(outputPath);

            List<string> output = new List<string>();

            int xDpi = 200;
            int yDpi = 200;

            OnExtractionStart();

            for (int pageNumber = 1; pageNumber <= _rasterizer.PageCount; pageNumber++)
            {
                // get output file name
                string pageFilePath = string.Format("{0}\\{1}_{2}.png", outputPath, _file.Name, pageNumber);

                // rasterize the page
                Image img = _rasterizer.GetPage(xDpi, yDpi, pageNumber);

                // save it and add to output list
                img.Save(pageFilePath, ImageFormat.Png);
                output.Add(pageFilePath);

                // call event handler to let others know we have extracted a page
                OnPageExtracted(pageFilePath);

                log.Debug(pageFilePath);
            }

            _rasterizer.Close();

            OnExtractionComplete();

            return output;
        }
    }
}
