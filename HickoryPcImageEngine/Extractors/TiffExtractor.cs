using HickoryPc.ImageEngine.IO;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace HickoryPc.ImageEngine.Extractors
{
    class TiffExtractor : FileExtractor
    {

        private TiffImage _tiff = null;

        public TiffExtractor(string imageFile) : base(imageFile)
        {
            Initialize();
        }

        public TiffExtractor(FileInfo imageFile) : base(imageFile)
        {
            Initialize();
        }

        private void Initialize()
        {
            if (_file.Extension.ToLower() != ".tiff" && _file.Extension.ToLower() != ".tif")
            {
                throw new ImageExtractionException("Invalid TIFF");
            }
            _tiff = new TiffImage(_file.FullName);
            SetTotalPages();
        }

        override protected void SetTotalPages()
        {
            TotalPages = _tiff.PageCount;
        }

        public override void Dispose()
        {

        }

        /// <summary>
        /// Performs the actual extraction. Should call
        /// </summary>
        /// <param name="startPage"></param>
        /// <param name="lastPage"></param>
        /// <returns></returns>
        override protected List<string> DoPageExtraction(int startPage, int lastPage)
        {
            string dir = String.Format("{0}\\{1}", FileHelper.TempDir, _file.Name);

            Directory.CreateDirectory(dir);

            List<string> output = new List<string>();

            for (int pageNumber = startPage; pageNumber <= lastPage; pageNumber++)
            {
                string file = string.Format("{0}\\{1}_{2}.png", dir, _file.Name, pageNumber);
                BitmapBytes bb = _tiff.GetPage(pageNumber);
                using (Bitmap bmp = bb.Bitmap)
                {
                    bmp.Save(file, ImageFormat.Png);
                    OnPageExtracted(file);
                    output.Add(file);
                }
            }

            return output;
        }
    }
}
