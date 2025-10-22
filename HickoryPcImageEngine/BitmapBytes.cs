using System;
using System.Drawing;
using System.IO;

namespace HickoryPc.ImageEngine
{
    /// <summary>
    /// Class for saving a bitmap in memory bytes instead of a huge bitmap object. Converts image to an 8BPP PNG FORMAT bitmap
    /// </summary>
    public class BitmapBytes
    {
        private byte[] _bytes;

        /// <summary>
        /// Gets/Sets bitmap
        /// </summary>
        public Bitmap Bitmap
        {
            get
            {
                // DONT dispose the memory stream. It will close once the bitmap is disposed
                return new Bitmap(new MemoryStream(_bytes));
            }
            set
            {
                if (value != null)
                {
                    using (MemoryStream stream = new MemoryStream())
                    {
                        // ensure we are working with an 8BPP indexed image
                        using (Bitmap bmp = BPPConverter.CopyToBpp((Bitmap)value, 8))
                        {
                            bmp.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                            _bytes = stream.ToArray();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Creates an 8BPP PNG format BitmapBytes from byte array
        /// </summary>
        /// <param name="bytes"></param>
        public BitmapBytes(Byte[] bytes)
        {
            if (bytes != null)
            {
                _bytes = bytes;
            }
        }

        /// <summary>
        /// Creates an 8BPP PNG format BitmapBytes from an existing Bitmap
        /// </summary>
        /// <param name="bitmap"></param>
        public BitmapBytes(Bitmap bitmap)
        {
            Bitmap = bitmap;
        }

        /// <summary>
        /// Creates an 8BPP PNG format BitmapBytes from a file
        /// </summary>
        /// <param name="fromFile"></param>
        public BitmapBytes(string fromFile)
        {
            if (!File.Exists(fromFile)) { throw new FileNotFoundException($"Could locate file: {fromFile}."); }
            Bitmap = (Bitmap)Image.FromFile(fromFile, true);
        }
    }
}
