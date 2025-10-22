using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Text;
using Microsoft.Extensions.Logging;
using Tesseract;
using ImageFormat = System.Drawing.Imaging.ImageFormat;

namespace HickoryPc.ImageEngine.OCR
{
    public class CCGOCR : IDisposable, IOcr
    {

        private static ILogger<CCGOCR> _logger;

        // default engine
        public OCREngineType OCREngine = OCREngineType.Tesseract;
        public const int TESSERACT_VERSION = 3;

        private TesseractEngine _tessEngine;

        private List<string> _bitmapFiles = new List<string>();

        public List<string> GetBitmapFiles()
        {
            return _bitmapFiles;
        }

        public PageSegMode PageSegmentationMode { get; set; }
        public bool TesseractUseWhitelist { get; set; }
        public string TesseractWhitelist { get; set; }
        public bool TesseractCheckOrientation { get; set; }
        public bool TesseractUseDictionary { get; set; }


        public CCGOCR(OCREngineType engineType, ILogger<CCGOCR> logger)
        {
            _logger = logger;
            this.OCREngine = engineType;
            this._init();
        }

        public void Dispose()
        {
            if (_tessEngine != null)
            {
                _tessEngine.Dispose();
            }
        }

        private void _init()
        {
            // set whitelist to true by default
            this.TesseractUseWhitelist = true;
            TesseractUseDictionary = true;
            ResetWhiteList();
            PageSegmentationMode = PageSegMode.Auto;
        }

        /// <summary>
        /// Resets the white list to it's default setting: "0123456789ABCDEFHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz+-*/=\";:?,.()<>!@#$%&[]{}_";
        /// </summary>
        public void ResetWhiteList()
        {
            TesseractWhitelist = "0123456789ABCDEFHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz+-*/=\";:?,.()<>!@#$%&[]{}_";
        }


        /// <summary>
        /// Determine's an image's roatation; This is expensive as it actually does the OCR as well (because it must, to determine orientation)
        /// </summary>
        /// <param name="image">The image to check</param>
        /// <returns>The image's current rotation</returns>
        public Orientation GetImageOrientation(System.Drawing.Image image)
        {

            if (image == null) { return Orientation.PageUp; }

            TesseractCheckOrientation = true;
            // init (or re-init) tesseract
            _tesseractInit();
            _tessEngine.DefaultPageSegMode = PageSegMode.OsdOnly;

            // copy image, ensuring it's in the right format
            var isCorrectFormat = image.PixelFormat == System.Drawing.Imaging.PixelFormat.Format8bppIndexed;
            using (Bitmap imgClone = isCorrectFormat ? (Bitmap)image.Clone() : _ChangePixelFormat((Bitmap)image, System.Drawing.Imaging.PixelFormat.Format8bppIndexed))
            using (Page page = _tessEngine.Process(BitmapToPix(imgClone)))
            {

                float confidence = 0;
                Orientation orientation = Orientation.PageUp; // default to page up

                try
                {
                    page.DetectBestOrientation(out orientation, out confidence);
                }
                catch (TesseractException)
                {
                    orientation = Orientation.PageUp;
                }

                return orientation;
            }
        }

        /// <summary>
        /// Analyze the image and rotate as needed
        /// </summary>
        /// <param name="image"></param>
        public void CorrectOrientation(System.Drawing.Image image)
        {
            if (image == null) { throw new ArgumentNullException("Can't fix orientation. Image is null."); }

            RotateFlipType rotationNeeded = RotateFlipType.RotateNoneFlipNone;

            var currentOrientation = GetImageOrientation(image);
            switch (currentOrientation)
            {
                case Tesseract.Orientation.PageLeft:
                    rotationNeeded = RotateFlipType.Rotate90FlipNone;
                    break;
                case Tesseract.Orientation.PageRight:
                    rotationNeeded = RotateFlipType.Rotate270FlipNone;
                    break;
                case Tesseract.Orientation.PageDown:
                    rotationNeeded = RotateFlipType.Rotate180FlipNone;
                    break;
                default:
                    // do nothing, orientation already correct
                    break;
            }

            // rotate if needed
            if (rotationNeeded > 0) { image.RotateFlip(rotationNeeded); }

            return;
        }


        ///<summary>
        /// Makes sure tessnet is init
        ///</summary>
        private void _tesseractInit()
        {
            if (TESSERACT_VERSION == 3)
            {
                _tessEngine = new TesseractEngine("tessdata", "eng");
                if (this.TesseractUseWhitelist)
                {
                    _tessEngine.SetVariable("tessedit_char_whitelist", TesseractWhitelist);
                }

                if (this.TesseractCheckOrientation)
                {
                    _tessEngine.DefaultPageSegMode = PageSegMode.AutoOsd;
                }
                else
                {
                    _tessEngine.DefaultPageSegMode = PageSegMode.Auto;
                }

                _tessEngine.SetVariable("load_system_dawg", TesseractUseDictionary);
                _tessEngine.SetVariable("load_freq_dawg", TesseractUseDictionary);

                //testing
                _tessEngine.SetVariable("tessedit_fix_fuzzy_spaces", true);


            }


        }

        ///<summary>
        /// OCR a Bitmap FILE
        ///</summary>
        public string OCRBitmap(string fileName)
        {
            if (OCREngine == OCREngineType.Tesseract)
            {

                return this._Tesseract3OCR(fileName);
            }
            else
            {
                throw new Exception("Unrecognized OCR Engine");
            }
        }

        ///<summary>
        /// OCR a Bitmap. Saves the bitmap to a temporary file first, then calles OCRFile
        ///</summary>
        public string OCRBitmap(Bitmap img, Rectangle rect = new Rectangle())
        {
            Bitmap ocrIMG;
            if (!rect.IsEmpty)
            {
                var ccgImage = new CvImage(img);
                ccgImage.Crop(rect);
                ocrIMG = ccgImage.ToBitmap();
            }
            else
            {
                ocrIMG = new Bitmap(img);
            }

            if (OCREngine == OCREngineType.Tesseract)
            {
                string ocrResult = _Tesseract3OCR(ocrIMG);
                ocrIMG.Dispose();
                return ocrResult;
            }
            else
            {
                throw new Exception("Invalid OCR Engine");
            }

        }

        ///<summary>
        /// OCR a specified region of a file
        ///</summary>
        public string OCRFile(string fileName, Rectangle rect = new Rectangle(), Boolean numericOnly = false)
        {

            // if we pass a bitmap file already, and don't need a specific area, then ocr the file without any conversion
            if (fileName.EndsWith(".bmp") && rect.IsEmpty)
            {
                return this.OCRBitmap(fileName);
            }

            var ccgImage = new CvImage(fileName);

            return this.OCRBitmap(ccgImage.ToBitmapGrayscale(), rect);

        }

        public string OCRFileWithMoveRect(string fileName, Rectangle rect, Action<string, Rectangle> updateDisplay)
        {
            string attempt;
            Rectangle originalRect = rect;
            Rectangle newRect = new Rectangle();

            for (var i = 0; i <= 8; i++)
            {
                switch (i)
                {
                    case 0:
                        // attempt original rectangle first
                        newRect = rect;
                        break;
                    case 1:
                        newRect = new Rectangle(originalRect.X + 10, originalRect.Y, originalRect.Width, originalRect.Height);
                        break;
                    case 2:
                        newRect = new Rectangle(originalRect.X - 10, originalRect.Y, originalRect.Width, originalRect.Height);
                        break;
                    case 3:
                        newRect = new Rectangle(originalRect.X, originalRect.Y + 10, originalRect.Width, originalRect.Height);
                        break;
                    case 4:
                        newRect = new Rectangle(originalRect.X, originalRect.Y - 10, originalRect.Width, originalRect.Height);
                        break;
                    case 5:
                        newRect = new Rectangle(originalRect.X + 15, originalRect.Y, originalRect.Width, originalRect.Height);
                        break;
                    case 6:
                        newRect = new Rectangle(originalRect.X - 15, originalRect.Y, originalRect.Width, originalRect.Height);
                        break;
                    case 7:
                        newRect = new Rectangle(originalRect.X, originalRect.Y + 15, originalRect.Width, originalRect.Height);
                        break;
                    case 8:
                        newRect = new Rectangle(originalRect.X, originalRect.Y - 15, originalRect.Width, originalRect.Height);
                        break;

                }

                //log.Debug(newRect.X + "," + newRect.Y);

                updateDisplay(fileName, newRect);
                attempt = this.OCRFile(fileName, newRect);

                if (attempt != "[UNKNOWN]") { return attempt; }
            }

            return "[UNKNOWN]";

        }





        /// <summary>
        /// Do OCR on a file. Loads file into memory then calls tesseract
        /// </summary>
        /// <param name="fileName"></param>
        /// <returns></returns>
        private string _Tesseract3OCR(String fileName)
        {
            using (Bitmap image = new Bitmap(fileName))
            {
                return _Tesseract3OCR(image);
            }
        }

        private Bitmap _ChangePixelFormat(Bitmap inputImage, System.Drawing.Imaging.PixelFormat newFormat)
        {
            return inputImage.Clone(new Rectangle(0, 0, inputImage.Width, inputImage.Height), newFormat);
        }

        /// <summary>
        /// Rotates an image to be straight up based on it's current orientation
        /// </summary>
        /// <param name="image"></param>
        /// <param name="orientation"></param>
        /// <returns></returns>
        private Bitmap _RotateImage(Bitmap image, Orientation orientation)
        {
            switch (orientation)
            {
                case Orientation.PageLeft:
                    image.RotateFlip(RotateFlipType.Rotate90FlipNone);
                    break;
                case Orientation.PageRight:
                    image.RotateFlip(RotateFlipType.Rotate270FlipNone);
                    break;
                case Orientation.PageDown:
                    image.RotateFlip(RotateFlipType.Rotate180FlipNone);
                    break;
            }
            return image;
        }

        /// <summary>
        /// Checks an image's rotation and rotates it if necessary
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public Bitmap CorrectImageRotation(Bitmap image)
        {
            Orientation orientation = GetImageOrientation(image);
            return _RotateImage(image, orientation);
        }

        /// <summary>
        /// Converts the public CCG iterator level to the tesseract one, so consuming projects don't need to reference tesseract
        /// </summary>
        /// <param name="level"></param>
        /// <returns></returns>
        private Tesseract.PageIteratorLevel ConvertLevel(PageIteratorLevel level)
        {
            switch (level)
            {
                case PageIteratorLevel.Block:
                    return Tesseract.PageIteratorLevel.Block;
                case PageIteratorLevel.Para:
                    return Tesseract.PageIteratorLevel.Para;
                case PageIteratorLevel.Symbol:
                    return Tesseract.PageIteratorLevel.Symbol;
                case PageIteratorLevel.TextLine:
                    return Tesseract.PageIteratorLevel.TextLine;
                case PageIteratorLevel.Word:
                    return Tesseract.PageIteratorLevel.Word;
                default:
                    return Tesseract.PageIteratorLevel.Word;
            }
        }

        /// <summary>
        /// Get the OCR results broken down by desired level
        /// </summary>
        /// <param name="image"></param>
        /// <param name="iteratorLevel"></param>
        /// <returns></returns>
        public List<OcrResult> GetPositions(Bitmap image, PageIteratorLevel iteratorLevel = PageIteratorLevel.Word)
        {
            if (image == null) { return null; }

            var output = new List<OcrResult>();

            Bitmap imgClone = null;
            Page page = null;

            // force 8bpp image for OCR
            imgClone = image.PixelFormat == PixelFormat.Format8bppIndexed ? image : image.Clone(new Rectangle(0, 0, image.Width, image.Height), PixelFormat.Format8bppIndexed);

            _tesseractInit();

            var tesseractIteratorLevel = ConvertLevel(iteratorLevel);

            try
            {
                using (page = _tessEngine.Process(BitmapToPix(imgClone)))
                {
                    var resultIterator = page.GetIterator();
                    do
                    {
                        float conf = resultIterator.GetConfidence(tesseractIteratorLevel);
                        string txt = resultIterator.GetText(tesseractIteratorLevel);
                        Rect tRect = new Rect();
                        resultIterator.TryGetBoundingBox(tesseractIteratorLevel, out tRect);
                        var bounds = new Rectangle(tRect.X1, tRect.Y1, tRect.Width, tRect.Height);
                        output.Add(new OcrResult { Bounds = bounds, Confidence = conf, Text = txt });

                    } while (resultIterator.Next(tesseractIteratorLevel));

                    return output;
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug("TESSERACT EXCEPTION: " + ex.Message);
                throw new AggregateException("An exception was thrown in tesseract OCR", ex);
            }
            finally
            {
                if (imgClone != null) { imgClone.Dispose(); }
                if (page != null) { page.Dispose(); }
            }
        }




        ///<summary>
        /// Perform Tesseract 3.02 OCR on a bitmap
        ///</summary>
        private string _Tesseract3OCR(Bitmap image)
        {

            if (image == null) { return ""; }

            Bitmap imgClone = null;
            Page page = null;

            // binarize image
            if (image.PixelFormat == System.Drawing.Imaging.PixelFormat.Format8bppIndexed)
            {
                imgClone = image;
            }
            else
            {
                //imgClone = CCG.Doxscan.BPPConverter.CopyToBpp(image, 1);
                imgClone = image.Clone(new Rectangle(0, 0, image.Width, image.Height), System.Drawing.Imaging.PixelFormat.Format8bppIndexed);
            }

            // testing only
            /*
            image.Save(@"c:\imgtmp\ocroriginal.bmp");
            CCGImage img = new CCGImage(imgClone);
            img.Save(@"c:\imgtmp\ccgimg.png", ImageMagick.MagickFormat.Png);
            img.image.Scale(new ImageMagick.Percentage(6d));
            img.Save(@"c:\imgtmp\scaled600.png", ImageMagick.MagickFormat.Png);
            imgClone = img.ToBitmap(System.Drawing.Imaging.PixelFormat.Format8bppIndexed);
             */

            _tesseractInit();

            try
            {
                using (page = _tessEngine.Process(BitmapToPix(imgClone)))
                {

                    /*
                    var resultIterator = page.GetIterator();
                    do
                    {

                        log.Debug("RESULT: " + resultIterator.GetText(PageIteratorLevel.Word) + " - " + resultIterator.GetConfidence(PageIteratorLevel.Word));
                        var choiceIterator = resultIterator.GetChoiceIterator();
                        do
                        {
                            log.Debug("CHOICE: " + choiceIterator.GetText() + " - " + choiceIterator.GetConfidence());
                        } while (choiceIterator.Next());

                        
                        
                    } while (resultIterator.Next(PageIteratorLevel.Word));
                    */


                    // NOTE: enabling these will probably cause GDI exceptions when running multithreaded (maybe even single threaded)
                    //this was used to draw on an image to see how tesseract segments it
                    //Bitmap segmented = DrawTesseractBoundingBoxes(page, image);
                    //segmented.Save(@"c:\imgtmp\tess_bounding.png", System.Drawing.Imaging.ImageFormat.Png);                        
                    //page.GetThresholdedImage().Save(@"c:\imgtmp\tess_thresholded.png", ImageFormat.Png); 

                    String text = "";
                    /*
                    ResultIterator it = page.GetIterator();
                    ElementProperties prop = it.GetProperties();
                    PolyBlockType bt = it.BlockType;
                    float conf = it.GetConfidence(PageIteratorLevel.Block);
                    string txt = it.GetText(PageIteratorLevel.Block);
                    Rect tRect = new Rect();
                    it.TryGetBoundingBox(PageIteratorLevel.Block, out tRect);
                    
                    log.Debug("");
                     */
                    try
                    {
                        //var x = System.Diagnostics.Stopwatch.StartNew();
                        text = page.GetText();
                        //log.Debug("Got text in: " + x.ElapsedMilliseconds); x.Restart();
                        //var hocr = page.GetHOCRText(1);
                        //log.Debug("Got hOCR in: " + x.ElapsedMilliseconds);
                        //log.Debug(hocr);
                    }
                    catch (InvalidOperationException)
                    {
                        text = "";
                    }
                    catch (AccessViolationException)
                    {
                        text = "";
                    }



                    text = text.Trim();

                    /*
                        I think this was because I was converting to 1bpp and when tess did thresholding, it added a black line
                    // look, i don't know what is going on here, but I keep getting a space with an I then 2 new lines, so i'm fixing that. 
                    // if a number actually DOES end with a space and an I, well then it will get cut off to, but i'd rather that than have
                    // every number have this extra letter
                    if (text.Length > 3 && text.ToUpper().Substring(text.Length - 2) == " I")
                    {
                        text = text.Substring(0, text.Length - 2);
                    }
                     */

                    return text;
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug("TESSERACT EXCEPTION: " + ex.Message);
                throw new AggregateException("An exception was thrown in tesseract OCR", ex);
            }
            finally
            {
                if (imgClone != null) { imgClone.Dispose(); }
                if (page != null) { page.Dispose(); }
            }
        }

        /// <summary>
        /// var lookup = new Dictionary<char, char>
        ///    {
        ///        { '`',  '-' },
        ///        { 'இ', '-' },
        ///    };
        /// </summary>
        /// <param name="subject"></param>
        /// <param name="lookup"></param>
        /// <returns>String with characters replaced</returns>
        public static string DictionaryReplace(string subject, Dictionary<char, char> lookup)
        {
            char r;

            var result = subject.Select(c => lookup.TryGetValue(c, out r) ? r : c);

            return new string(result.ToArray());
        }

        /// <summary>
        /// var lookup = new Dictionary&lt;string,string&gt;
        ///    {
        ///        { "co.",  "company" },
        ///        { "inc.", "incorporated" },
        ///        { "cxeck", "check" },
        ///        { "1nv", "inv" }
        ///    };
        /// </summary>
        /// <param name="subject">The string to perform operation on</param>
        /// <param name="lookup">Dictionary of values to replace</param>
        /// <param name="replaceIndividually">Optional. If true, looks at each character in the string instead of the string as a whole.</param>
        /// <returns></returns>
        public static string DictionaryReplace(string subject, Dictionary<string, string> lookup, bool replaceIndividually = false)
        {
            StringBuilder sb = new StringBuilder(subject);

            foreach (KeyValuePair<string, string> pair in lookup)
            {
                sb.Replace(pair.Key, pair.Value);
            }

            return sb.ToString();
        }


        /// <summary>
        /// Draws bounding boxes on all levels of tesseract's page segmentation
        /// </summary>
        /// <param name="page"></param>
        /// <param name="image"></param>
        /// <returns></returns>
        private Bitmap DrawTesseractBoundingBoxes(Page page, Bitmap image)
        {
            Bitmap graphicsClone = (Bitmap)image.Clone();

            using (Graphics testGraphics = Graphics.FromImage(graphicsClone))
            {
                using (PageIterator pageIterator = page.AnalyseLayout())
                {
                    pageIterator.Begin();

                    Rect symbolBounds;

                    do
                    {
                        if (pageIterator.TryGetBoundingBox(Tesseract.PageIteratorLevel.Word, out symbolBounds))
                        {
                            Rectangle draw = new Rectangle(symbolBounds.X1, symbolBounds.Y1, symbolBounds.Width, symbolBounds.Height);
                            Pen pen = new Pen(Color.Purple, 2);
                            testGraphics.DrawRectangle(pen, draw);
                        }
                    } while (pageIterator.Next(Tesseract.PageIteratorLevel.Word));

                    pageIterator.Begin();

                    /*
                        do
                        {
                            if (pageIterator.TryGetBoundingBox(PageIteratorLevel.Para, out symbolBounds))
                            {
                                Rectangle draw = new Rectangle(symbolBounds.X1, symbolBounds.Y1, symbolBounds.Width, symbolBounds.Height);
                                Pen pen = new Pen(Color.Green, 2);
                                testGraphics.DrawRectangle(pen, draw);
                            }
                        } while (pageIterator.Next(PageIteratorLevel.Para));

                        pageIterator.Begin();

                        do
                        {
                            if (pageIterator.TryGetBoundingBox(PageIteratorLevel.Block, out symbolBounds))
                            {
                                Rectangle draw = new Rectangle(symbolBounds.X1, symbolBounds.Y1, symbolBounds.Width, symbolBounds.Height);
                                Pen pen = new Pen(Color.Blue, 2);
                                testGraphics.DrawRectangle(pen, draw);
                            }
                        } while (pageIterator.Next(PageIteratorLevel.Block));
                        

                        do
                        {
                            if (pageIterator.TryGetBoundingBox(PageIteratorLevel.TextLine, out symbolBounds))
                            {
                                Rectangle draw = new Rectangle(symbolBounds.X1, symbolBounds.Y1, symbolBounds.Width, symbolBounds.Height);
                                Pen pen = new Pen(Color.Orange, 2);
                                testGraphics.DrawRectangle(pen, draw);
                            }
                        } while (pageIterator.Next(PageIteratorLevel.TextLine));
                        */

                }
            }

            return graphicsClone;
        }

        private Pix BitmapToPix(Bitmap bitmap)
        {
            using (var stream = new System.IO.MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Bmp);
                stream.Position = 0;
                return Pix.LoadFromMemory(stream.ToArray());
            }
        }


    }
}