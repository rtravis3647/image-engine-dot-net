using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using HickoryPc.ImageEngine.OCR;
using System.Drawing;
using HickoryPc.ImageEngine.Licensing;
using Orientation = Tesseract.Orientation;


namespace HickoryPc.ImageEngine
{
    public class CvImage : IDisposable
    {
        public Image<Rgb, Byte> Image;

        public Color BackgroundColor = Color.White;

        /// <summary>
        /// Create an empty image with specific size
        /// </summary>
        /// <param name="width"></param>
        /// <param name="height"></param>
        public CvImage(int width, int height)
        {
            Image = new Image<Rgb, byte>(width, height);
            LicenseManager.Demand();
        }

        public CvImage(System.Drawing.Image image)
        {
            Image = ((Bitmap)image).ToImage<Rgb, byte>();
            LicenseManager.Demand();
        }

        public CvImage(string imageFile)
        {
            Image = new Image<Rgb, byte>(imageFile);
            LicenseManager.Demand();
        }


        /// <summary>
        /// Finds the angle of skew
        /// </summary>
        /// <returns></returns>
        public double GetSkewAngle()
        {
            using (Image<Gray, byte> image = Image.Convert<Gray, byte>())
            {
                // use canny edge detector to get w negative image with outlines
                using (Image<Gray, Byte> cannyEdges = image.Canny(50, 150, 3, false))
                {

                    // use canny edges to get lines
                    LineSegment2D[] lines = cannyEdges.HoughLinesBinary(1, Math.PI / 180, 100, 500, 100)[0]; //Get the lines from the first channel

                    // no lines found, return copy of original image
                    if (lines.Count() == 0) { return 0; }

                    // get angles of only lines that are within a certain threshold off
                    List<double> anglesThatCount = new List<double>();

                    for (int i = 0; i < lines.Length; i++)
                    {

                        double theta = 0;
                        theta = Math.Atan2((double)(lines[i].P2.Y - lines[i].P1.Y), (double)(lines[i].P2.X - lines[i].P1.X));

                        // change theta to angle
                        double angle = theta * 180 / Math.PI;

                        // account for vertical lines
                        if (angle < -10) { angle = 90 + angle; }
                        if (angle > 10) { angle = -90 + angle; }

                        // keep only angles that are +/- 2 degrees
                        if (angle < 2 && angle > -2) { anglesThatCount.Add(angle); }

                    }

                    // get average of all angles
                    if (anglesThatCount.Count == 0) { return 0; }
                    double betterAverage = anglesThatCount.Average();

                    return -betterAverage;
                }
            }
        }

        /// <summary>
        /// Tries to deskew image using EmguCV Hough Lines
        /// </summary>
        public void Deskew()
        {
            double angle = GetSkewAngle();

            Image.Rotate(angle, new Rgb(Color.White), false);
        }

        /// <summary>
        /// Correct image orientation by using OCR
        /// </summary>
        public void CorrectOrientation(CCGOCR ocr)
        {
            var orientation = ocr.GetImageOrientation(Image.ToBitmap());
            switch (orientation)
            {
                case Orientation.PageDown:
                    Image = Image.Rotate(180, new Rgb(Color.White), false);
                    break;
                case Orientation.PageLeft:
                    Image = Image.Rotate(90, new Rgb(Color.White), false);
                    break;
                case Orientation.PageRight:
                    Image = Image.Rotate(-90, new Rgb(Color.White), false);
                    break;
            }
        }

        /// <summary>
        /// Draw text on image
        /// </summary>
        /// <param name="text"></param>
        /// <param name="location"></param>
        public void DrawText(string text, Point bottomLeft, double scale)
        {
            Image.Draw(text, bottomLeft, FontFace.HersheyPlain, scale, new Rgb(Color.LawnGreen), 2);
        }

        /// <summary>
        /// Converts to a bitmap
        /// </summary>
        /// <returns></returns>
        public Bitmap ToBitmap()
        {
            return Image.ToBitmap();
        }

        /// <summary>
        /// Converts to a grayscale bitmap
        /// </summary>
        /// <returns></returns>
        public Bitmap ToBitmapGrayscale()
        {
            return Image.Convert<Gray, byte>().ToBitmap();
        }

        public Rectangle FindLargestRectangleByWidthContainingPoint(Point point)
        {
            using (var img = Image.Convert<Gray, byte>())
            {
                var data = img.Data;
                var leftMost = GetLeftmostBackground(point);
                var rightMost = GetRightmostBackground(point);
                var topMost = GetTopmostBackground(point);
                var bottomMost = GetBottommostBackground(point);
                var width = rightMost - leftMost;
                var height = bottomMost - topMost;
                //System.Diagnostics.Debug.WriteLine(leftMost + "," + topMost + "," + width + "," + height);
                return new Rectangle(leftMost, topMost, width, height);
            }
        }

        /// <summary>
        /// Scans an image from letf to right, top to bottom to find a pixel matching a given color,
        /// allowing for a margin of difference
        /// </summary>
        /// <param name="color"></param>
        /// <param name="errorMargin"></param>
        /// <returns></returns>
        public Point FindFirstPixelOfColor(Color color, double errorMargin = 0.2)
        {
            var width = Image.Width;
            var height = Image.Height;
            var data = Image.Data;

            for (var col = 0; col < width; col++)
            {
                for (var row = 0; row < height; row++)
                {
                    var r = data[row, col, 0];
                    var g = data[row, col, 1];
                    var b = data[row, col, 2];

                    var rMin = r * (1 - errorMargin);
                    var rMax = r * (1 + errorMargin);

                    var gMin = g * (1 - errorMargin);
                    var gMax = g * (1 + errorMargin);

                    var bMin = b * (1 - errorMargin);
                    var bMax = b * (1 + errorMargin);

                    if ((color.R >= rMin && color.R <= rMax) &&
                        (color.G >= gMin && color.G <= gMax) &&
                        (color.B >= bMin && color.B <= bMax))
                    {
                        return new Point(col, row);
                    }
                }
            }
            return Point.Empty;
        }

        /// <summary>
        /// Finds all pixels of a certain color (with an allowable difference) in the image
        /// </summary>
        /// <param name="color"></param>
        /// <param name="errorMargin"></param>
        /// <returns></returns>
        public List<Point> FindPixelsOfColor(Color color, double errorMargin = 0.2)
        {
            var width = Image.Width;
            var height = Image.Height;
            var data = Image.Data;
            var output = new List<Point>();

            for (var col = 0; col < width; col++)
            {
                for (var row = 0; row < height; row++)
                {
                    var r = data[row, col, 0];
                    var g = data[row, col, 1];
                    var b = data[row, col, 2];

                    var rMin = r * (1 - errorMargin);
                    var rMax = r * (1 + errorMargin);

                    var gMin = g * (1 - errorMargin);
                    var gMax = g * (1 + errorMargin);

                    var bMin = b * (1 - errorMargin);
                    var bMax = b * (1 + errorMargin);

                    if ((color.R >= rMin && color.R <= rMax) &&
                        (color.G >= gMin && color.G <= gMax) &&
                        (color.B >= bMin && color.B <= bMax))
                    {
                        output.Add(new Point(col, row));
                    }
                }
            }
            return output;
        }

        public List<Point> FindPixelsInColorRange(Color startColor, Color endColor)
        {
            var width = Image.Width;
            var height = Image.Height;
            var data = Image.Data;
            var output = new List<Point>();

            for (var col = 0; col < width; col++)
            {
                for (var row = 0; row < height; row++)
                {
                    var b = data[row, col, 0];
                    var g = data[row, col, 1];
                    var r = data[row, col, 2];

                    if ((r >= startColor.R && r <= endColor.R) &&
                        (g >= startColor.G && g <= endColor.G) &&
                        (b >= startColor.B && b <= endColor.B)
                        )
                    {
                        output.Add(new Point(col, row));
                    }
                }
            }
            return output;
        }

        private bool IsBackground(Point point)
        {
            var r = Image.Data[point.Y, point.X, 0];
            var g = Image.Data[point.Y, point.X, 1];
            var b = Image.Data[point.Y, point.X, 2];

            var tolerance = 10;

            var isWhite = (r >= (BackgroundColor.R - tolerance) && g >= (BackgroundColor.G - tolerance) && b >= (BackgroundColor.B - tolerance));

            return isWhite;

        }

        private int GetLeftmostBackground(Point startingPoint)
        {
            for (var i = startingPoint.X - 1; i >= 0; i--)
            {
                if (!IsBackground(new Point(i, startingPoint.Y)))
                {
                    return i + 1;
                }
            }
            return 0;
        }

        private int GetRightmostBackground(Point startingPoint)
        {
            for (var i = startingPoint.X + 1; i < Image.Width; i++)
            {
                if (!IsBackground(new Point(i, startingPoint.Y)))
                {
                    return i + 1;
                }
            }
            return Image.Width - 1;
        }

        private int GetTopmostBackground(Point startingPoint)
        {
            for (var i = startingPoint.Y - 1; i >= 0; i--)
            {
                if (!IsBackground(new Point(startingPoint.X, i)))
                {
                    return i + 1;
                }
            }
            return 0;
        }

        private int GetBottommostBackground(Point startingPoint)
        {
            for (var i = startingPoint.Y + 1; i < Image.Height; i++)
            {
                if (!IsBackground(new Point(startingPoint.X, i)))
                {
                    return i + 1;
                }
            }
            return Image.Height - 1;
        }

        /// <summary>
        /// Draw rectangles on the image. Negative thickness will result in filled rectangle (or use FillRectangles)
        /// </summary>
        /// <param name="rectangles"></param>
        /// <param name="color"></param>
        /// <param name="thickness"></param>
        public void DrawRectangles(IEnumerable<Rectangle> rectangles, Color color, int thickness)
        {
            foreach (var rectangle in rectangles)
            {
                DrawRectangle(rectangle, color, thickness);
            }
        }

        /// <summary>
        /// Draw a rectangle on the image. Negative thickness will result in filled rectangle (or use FillRectangle)
        /// </summary>
        /// <param name="rectangle"></param>
        /// <param name="color"></param>
        /// <param name="thickness"></param>
        public void DrawRectangle(Rectangle rectangle, Color color, int thickness)
        {
            Image.Draw(rectangle, new Rgb(color), thickness);
        }

        /// <summary>
        /// Fills rectangles with a color
        /// </summary>
        /// <param name="rectangles"></param>
        /// <param name="color"></param>
        public void FillRectangles(List<Rectangle> rectangles, Color color)
        {
            foreach (var rectangle in rectangles)
            {
                FillRectangle(rectangle, color);
            }
        }

        /// <summary>
        /// Draw a filled rectangle
        /// </summary>
        /// <param name="rectangle"></param>
        /// <param name="color"></param>
        public void FillRectangle(Rectangle rectangle, Color color)
        {
            Image.Draw(rectangle, new Rgb(color), -1);
        }

        /// <summary>
        /// Removes (fills with white) any row or column that is >= 90% all black
        /// </summary>
        public void RemoveLines()
        {
            byte[,,] imgData = Image.Data;
            int rows = Image.Rows;
            int cols = Image.Cols;

            byte black = 0;
            byte white = 255;

            List<int> rowsToClear = new List<int>();
            List<int> colsToClear = new List<int>();

            int blackPixelCount = 0;

            for (int row = 0; row < rows; row++)
            {
                blackPixelCount = 0;
                for (int col = 0; col < cols; col++)
                {
                    if (imgData[row, col, 0] == black) { blackPixelCount++; }
                }
                if (blackPixelCount > 0 && (float)blackPixelCount / (float)cols > 0.90) { rowsToClear.Add(row); }
            }

            for (int col = 0; col < cols; col++)
            {
                blackPixelCount = 0;
                for (int row = 0; row < rows; row++)
                {
                    if (imgData[row, col, 0] == black) { blackPixelCount++; }
                }
                if (blackPixelCount > 0 && (float)blackPixelCount / (float)rows > 0.90) { colsToClear.Add(col); }
            }

            if (rowsToClear.Count > 0)
            {
                foreach (int row in rowsToClear)
                {
                    for (int i = 0; i < cols; i++)
                    {
                        imgData[row, i, 0] = white;
                        imgData[row, i, 1] = white;
                        imgData[row, i, 2] = white;
                    }
                }
            }

            if (colsToClear.Count > 0)
            {
                foreach (int col in colsToClear)
                {
                    for (int i = 0; i < rows; i++)
                    {
                        imgData[i, col, 0] = white;
                    }
                }
            }
        }

        /// <summary>
        /// Erode the image. Makes objects thicker. Erodes in both horizontal and vertical directions
        /// </summary>
        /// <param name="iterations"></param>
        public void Erode(int iterations)
        {
            Image = Image.Erode(iterations);
        }

        /// <summary>
        /// Erodes in the horizontal direction
        /// </summary>
        /// <param name="iterations"></param>
        public void ErodeHorizontal(int iterations)
        {
            var eroder = CvInvoke.GetStructuringElement(MorphShapes.Rectangle, new Size(5, 1), new Point(-1, -1));
            var output = Image.CopyBlank();
            CvInvoke.Erode(Image, output, eroder, new Point(-1, -1), iterations, BorderType.Constant, new MCvScalar(0));
            Image = output;
        }

        /// <summary>
        /// Erodes right only
        /// </summary>
        /// <param name="iterations"></param>
        public void ErodeRight(int iterations)
        {
            var eroder = CvInvoke.GetStructuringElement(MorphShapes.Rectangle, new Size(5, 1), new Point(4, 0));
            var output = Image.CopyBlank();
            CvInvoke.Erode(Image, output, eroder, new Point(4, 0), iterations, BorderType.Constant, new MCvScalar(255, 255, 255));
            Image = output;
        }

        /// <summary>
        /// Erodes in both the up and down directions
        /// </summary>
        /// <param name="iterations"></param>
        public void ErodeVertical(int iterations)
        {
            var eroder = CvInvoke.GetStructuringElement(MorphShapes.Rectangle, new Size(1, 5), new Point(-1, -1));
            var output = Image.CopyBlank();
            CvInvoke.Erode(Image, output, eroder, new Point(-1, -1), iterations, BorderType.Constant, new MCvScalar(0));
            Image = output;
        }

        /// <summary>
        /// Erodes in the down direction
        /// </summary>
        /// <param name="iterations"></param>
        public void ErodeDown(int iterations)
        {
            var eroder = CvInvoke.GetStructuringElement(MorphShapes.Rectangle, new Size(1, 5), new Point(0, 4));
            var output = Image.CopyBlank();
            CvInvoke.Erode(Image, Image, eroder, new Point(0, 4), iterations, BorderType.Default, new MCvScalar(60));
            //Image = output;
        }


        /// <summary>
        /// Dialates the image. Makes objects thinner
        /// </summary>
        /// <param name="iterations"></param>
        public void Dialate(int iterations)
        {
            Image = Image.Dilate(iterations);
        }

        /// <summary>
        /// Fill blobs within a given size range with a color
        /// </summary>
        /// <param name="maxWidth"></param>
        /// <param name="maxArea"></param>
        /// <param name="maxHeight"></param>
        public void FillBlobs(int maxWidth, int maxHeight, Color color)
        {
            // get ALL blobs
            var rects = GetBlobRectangles();

            // fill only if below width and height
            foreach (var rectangle in rects)
            {
                if ((maxWidth == 0 || rectangle.Width <= maxWidth) && (maxHeight == 0 || rectangle.Height <= maxHeight))
                {
                    FillRectangle(rectangle, color);
                }
            }
        }


        /// <summary>
        /// Convert image to a bitmap then Base64 string. Use From Base64Bitmap to load 
        /// </summary>
        /// <returns></returns>
        public string ToBase64Bitmap()
        {
            using (System.IO.MemoryStream ms = new System.IO.MemoryStream())
            {
                Image.ToBitmap().Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                byte[] byteImage = ms.ToArray();
                return Convert.ToBase64String(byteImage); //Get Base64
            }
        }

        /// <summary>
        /// Load a base64 encoded bitmap
        /// </summary>
        /// <param name="base64string"></param>
        public static CvImage FromBase64Bitmap(string base64string)
        {
            // remove returns and spaces in string
            System.Text.StringBuilder sbText = new System.Text.StringBuilder(base64string, base64string.Length);
            sbText.Replace("\r", String.Empty);
            sbText.Replace("\n", String.Empty);
            sbText.Replace(" ", String.Empty);

            var bytes = Convert.FromBase64String(sbText.ToString());
            using (MemoryStream streamBitmap = new MemoryStream(bytes))
            {
                return new CvImage(new Bitmap((Bitmap)System.Drawing.Image.FromStream(streamBitmap)));
            }
        }


        /// <summary>
        /// Convert image to gray, then threshold to B&W
        /// </summary>
        /// <param name="byteValue"></param>
        public void Binarize(int byteValue = 235)
        {
            using (var gray = Image.Convert<Gray, byte>())
            using (var binary = gray.ThresholdBinary(new Gray(byteValue), new Gray(255)))
            {
                Image = binary.Convert<Rgb, byte>();
            }
        }

        /// <summary>
        /// Adds a border to the image. Modifies image.
        /// </summary>
        /// <param name="top">Amount of padding in PX to add to top</param>
        /// <param name="left">Amount of padding in PX to add to left</param>
        /// <param name="right">Amount of padding in PX to add to right</param>
        /// <param name="bottom">Amount of padding in PX to add to bottom</param>
        /// <param name="color">color to fill padded image with</param>
        public void AddBorder(int top, int left, int right, int bottom, Color color)
        {
            CvInvoke.CopyMakeBorder(Image, Image, top, bottom, left, right, BorderType.Constant, new MCvScalar(color.R, color.G, color.B));
        }

        /// <summary>
        /// Adds a border to the image. Modifies image.
        /// </summary>
        /// <param name="pixels">Amount of padding in PX to add to top</param>
        /// <param name="color">color to fill padded image with</param>
        public void AddBorder(int pixels, Color color)
        {
            var img = new UMat();
            CvInvoke.CopyMakeBorder(Image, img, pixels, pixels, pixels, pixels, BorderType.Constant, new MCvScalar(color.R, color.G, color.B));
            Image = img.ToImage<Rgb, Byte>();
        }

        /// <summary>
        /// Crop image to rect
        /// </summary>
        /// <param name="cropRect"></param>
        public void Crop(Rectangle cropRect)
        {
            Image = Image.Copy(cropRect);
        }

        /// <summary>
        /// Find contours in an image
        /// </summary>
        /// <returns></returns>
        public VectorOfVectorOfPoint FindContours()
        {

            VectorOfVectorOfPoint contours = new VectorOfVectorOfPoint();
            CvInvoke.FindContours(Image.Convert<Gray, Byte>(), contours, null, RetrType.Tree, ChainApproxMethod.ChainApproxSimple);
            return contours;
        }

        /// <summary>
        /// Draw the array of contours passed
        /// </summary>
        /// <param name="contours"></param>
        /// <param name="color"></param>
        public void DrawAllContours(Color color)
        {
            // -1 means draw all contours
            CvInvoke.DrawContours(Image, FindContours(), -1, new MCvScalar(color.B, color.G, color.R));
        }


        /// <summary>
        /// Find BLACK blobs on WHITE background. 
        /// </summary>
        /// <returns></returns>
        public List<Rectangle> GetBlobRectangles(int? minArea = null, int? maxArea = null)
        {
            var output = new List<Rectangle>();

            using (VectorOfVectorOfPoint contours = FindContours())
            {

                for (int i = 0; i < contours.Size; i++)
                {

                    double a = CvInvoke.ContourArea(contours[i], true);  //  Find the area of contour

                    // skip white blobs
                    if (a < 0) { continue; }

                    if ((minArea == null || a >= minArea.Value) && (maxArea == null || a <= maxArea.Value))
                    {
                        output.Add(CvInvoke.BoundingRectangle(contours[i]));
                    }
                }
            }

            return output;
        }

        /// <summary>
        /// Draw contours on the image
        /// </summary>
        public void DrawContours()
        {
            int largest_contour_index = 0;
            //double largest_area = 0;
            VectorOfPoint largestContour;

            using (Mat hierachy = new Mat())
            using (VectorOfVectorOfPoint contours = new VectorOfVectorOfPoint())
            {

                CvInvoke.FindContours(Image.Convert<Gray, Byte>(), contours, hierachy, RetrType.Tree, ChainApproxMethod.ChainApproxSimple);

                for (int i = 0; i < contours.Size; i++)
                {
                    double a = CvInvoke.ContourArea(contours[i], false);  //  Find the area of contour
                    if (a > 100)
                    {
                        var rect = CvInvoke.BoundingRectangle(contours[i]);
                        Image.Draw(rect, new Rgb(Color.Red), 3);

                        var r = new Random(DateTime.Now.Millisecond);
                        var color = new MCvScalar(r.Next(100, 200), r.Next(50, 225), r.Next(100, 200));
                        CvInvoke.DrawContours(Image, contours, i, color, 2);
                    }
                }

                //CvInvoke.DrawContours(Image, contours, largest_contour_index, new MCvScalar(0, 0, 255), 3, LineType.EightConnected, hierachy);
                largestContour = new VectorOfPoint(contours[largest_contour_index].ToArray());
            }


        }



        /// <summary>
        /// Save image to a file
        /// </summary>
        /// <param name="filename"></param>
        public void Save(string filename)
        {
            Image.Save(filename);
        }


        public void Dispose()
        {
            Image.Dispose();
        }

        public Size Size { get { return Image.Size; } }

        /// <summary>
        /// Removes (fills in white) any blob that is less than or equal to dotSize wide OR tall, without regard of the other dimension.
        /// First fills in blobs that are dotSize wide, then ones that are dotSize tall
        /// </summary>
        /// <param name="dotSize"></param>
        public void RemoveDots(int dotSize = 4)
        {
            // make sure image is binary first
            Binarize();

            // add white border so we don't end up with dots on the outside edge
            AddBorder(1, Color.White);

            // fill the blobs
            FillBlobs(0, dotSize, Color.White);
            FillBlobs(dotSize, 0, Color.White);
        }

        /// <summary>
        /// Smooths the image using Gaussian Blur
        /// </summary>
        /// <param name="kernelSize">The larger this number</param>
        public void SmoothGaussian(int kernelSize = 3)
        {
            Image = Image.SmoothGaussian(kernelSize);
        }

        /// <summary>
        /// Gets the smallest rectangle that has more than allowedPixels PER LINE starting from the outside edges.
        /// </summary>
        /// <param name="img">The EMGUCV image to use</param>
        /// <param name="allowedPixels">How many pixels per line or column to consider it the edge. So the 
        /// TOTAL pixels in the resulting rectangle would have allowedPixels * 4 (or more) black pixels.</param>
        /// <returns>Rectangle</returns>
        public Rectangle GetAutoCropRect(int allowedPixels = 15)
        {
            Byte[,,] imgData = this.Image.Data;

            // this is necessary since the data may be larger than the width
            // if the width is not a multiple of 4
            int fixWidth = imgData.GetLength(1) - this.Image.Width;

            // NOTE: This adds white padding, which will be auto-trimmed off so you do NOT need to do anything else with this info
            if (fixWidth > 0)
            {
                int lastCol = imgData.GetLength(1) - 1;
                int rows = imgData.GetLength(0);
                for (int c = lastCol; c > (lastCol - fixWidth); c--)
                {
                    for (int r = 0; r < rows; r++)
                    {
                        imgData[r, c, 0] = 255;
                    }
                }

            }

            System.Drawing.Point topLeft = GetTopLeft(imgData, allowedPixels);
            System.Drawing.Point bottomRight = GetBottomRight(imgData, allowedPixels);



            int width = bottomRight.X - topLeft.X;
            int height = bottomRight.Y - topLeft.Y;


            return new Rectangle(topLeft.X, topLeft.Y, width, height);

        }

        /// <summary>
        /// Finds the first row and column that have more black pixels than allowedPixels
        /// </summary>
        /// <param name="imgData"></param>
        /// <param name="allowedPixels"></param>
        /// <returns></returns>
        private Point GetTopLeft(byte[,,] imgData, int allowedPixels)
        {
            int top = 0;
            int left = 0;

            int blackPixels = 0;

            int rows = imgData.GetLength(0);
            int cols = imgData.GetLength(1);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (imgData[r, c, 0] != 255)
                    {
                        blackPixels++;
                    }
                }
                if (blackPixels > allowedPixels)
                {
                    top = r;
                    break;
                }
                else
                {
                    blackPixels = 0;
                }
            }

            blackPixels = 0;
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    if (imgData[r, c, 0] != 255)
                    {
                        blackPixels++;
                    }
                }
                if (blackPixels > allowedPixels)
                {
                    left = c;
                    break;
                }
                else
                {
                    blackPixels = 0;
                }
            }

            return new Point(left, top);
        }

        /// <summary>
        /// Finds the last row and column that have more black pixels than allowedPixels
        /// </summary>
        /// <param name="imgData"></param>
        /// <param name="allowedPixels"></param>
        /// <returns></returns>
        private Point GetBottomRight(byte[,,] imgData, int allowedPixels)
        {
            int bottom = 0;
            int right = 0;

            int blackPixels = 0;

            int rows = imgData.GetLength(0);
            int cols = imgData.GetLength(1);

            for (int r = rows - 1; r > 0; r--)
            {
                for (int c = cols - 1; c > 0; c--)
                {
                    if (imgData[r, c, 0] != 255)
                    {
                        blackPixels++;
                    }
                }
                if (blackPixels > allowedPixels) { bottom = r; break; }
            }

            // reset black pixel count
            blackPixels = 0;
            for (int c = cols - 1; c > 0; c--)
            {
                for (int r = rows - 1; r > 0; r--)
                {
                    if (imgData[r, c, 0] != 255)
                    {
                        blackPixels++;
                    }
                }
                if (blackPixels > allowedPixels)
                {
                    right = c;
                    break;
                }
                else
                {
                    blackPixels = 0;
                }
            }

            return new Point(right + 1, bottom + 1);
        }

        public void CopyOnto(CvImage image, Point point)
        {
            var size = Image.Size;
            Image.ROI = new Rectangle(point, image.Size);
            CvInvoke.cvCopy(image.Image, Image, IntPtr.Zero);
            Image.ROI = new Rectangle(new Point(0, 0), size);

        }

    }

}
