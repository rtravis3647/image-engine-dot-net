using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace HickoryPc.ImageEngine
{
    public class TiffImage : IDisposable
    {
        //private MagickImageCollection _collection = new MagickImageCollection();
        private readonly List<Image> _images = new List<Image>();

        public string OriginalFileName { get; private set; }
        public int PageCount { get; private set; }

        /// <summary>
        /// Create a new TiffImage from a tif file
        /// </summary>
        /// <param name="filename"></param>
        public TiffImage(string filename)
        {
            if (string.IsNullOrEmpty(filename)) { throw new ArgumentNullException("Missing filename"); }

            FileInfo fInfo = new FileInfo(filename);
            if (!fInfo.Exists) { throw new FileNotFoundException("File does not exist. Filename=" + fInfo.FullName); }
            OriginalFileName = fInfo.FullName;


            /* use image magick
            MagickReadSettings settings = new MagickReadSettings();
            settings.Density = new PointD(300, 300);
            settings.Format = MagickFormat.Tiff;
            _collection.Read(fInfo.FullName, settings);
            PageCount = _collection.Count;
            */

            // open tiff, select each page at a time, add to image list
            using (var bitmap = new Bitmap(filename))
            {
                PageCount = bitmap.GetFrameCount(FrameDimension.Page);
                for (var i = 0; i < PageCount; i++)
                {
                    bitmap.SelectActiveFrame(FrameDimension.Page, i);
                    MemoryStream byteStream = new MemoryStream();
                    bitmap.Save(byteStream, ImageFormat.Tiff);

                    // and then create a new Image from it
                    _images.Add(Image.FromStream(byteStream));

                }
            }


        }

        /// <summary>
        /// Dispose of the magickimage collection
        /// </summary>
        public void Dispose()
        {
            //_collection.Dispose();
        }

        public BitmapBytes GetPage(int pageNumber)
        {
            int index = pageNumber - 1;
            if (index < 0 || index > PageCount) { throw new ArgumentOutOfRangeException("Invalid page number"); }
            return new BitmapBytes((Bitmap)_images.ElementAt(index));
        }




    }
}
