using Emgu.CV;
using Emgu.CV.CvEnum;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Microsoft.Extensions.Logging;

namespace HickoryPc.ImageEngine
{
    public class CVTemplateMatcher
    {
        private ILogger<CVTemplateMatcher> _logger;

        public CVTemplateMatcher(ILogger<CVTemplateMatcher> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Does exhaustive template matching which slides the template image right to left, top to bottom across the subject image
        /// and returns a matrix of how good of a match at each location. The highest number is the best match for that template in that
        /// image. Better results are obtained by matching the template to an entire source image, but it takes longer so we give it an 
        /// area on which to focus instead. The area passed is then inflated by 20px (from the center) which helps provide a more accurate result
        /// </summary>
        /// <param name="scene"></param>
        /// <param name="obj"></param>
        /// <returns></returns>
        public TemplateMatchResult GetSimilarity(Bitmap scene, Bitmap obj)
        {
            using (Image<Gray, Byte> subject = new Image<Gray, Byte>(scene))
            using (Image<Gray, Byte> template = new Image<Gray, Byte>(obj))
            {
                return GetSimilarity(subject, template);
            }
        }

        /// <summary>
        /// Does exhaustive template matching which slides the template image right to left, top to bottom across the subject image
        /// and returns a matrix of how good of a match at each location. The highest number is the best match for that template in that
        /// image. Better results are obtained by matching the template to an entire source image, but it takes longer so we give it an 
        /// area on which to focus instead. The area passed is then inflated by 20px (from the center) which helps provide a more accurate result
        /// </summary>
        /// <param name="subjectImageFile"></param>
        /// <param name="templateImageFile"></param>
        /// <returns></returns>
        public TemplateMatchResult GetSimilarity(string subjectImageFile, string templateImageFile)
        {
            Image<Gray, Byte> subject = new Image<Gray, Byte>(subjectImageFile);
            Image<Gray, Byte> template = new Image<Gray, Byte>(templateImageFile);
            return GetSimilarity(subject, template);
        }

        [System.Runtime.ExceptionServices.HandleProcessCorruptedStateExceptions]
        public TemplateMatchResult GetSimilarity(Image<Gray, byte> scene, Image<Gray, byte> objectToFind)
        {
            try
            {
                Image<Gray, byte> subjectImage = null;

                // template must be smaller than subject, so add border to subject to make it the same size or larger than template
                if (objectToFind.Width > scene.Width || objectToFind.Height > scene.Height)
                {
                    int pixelsToAddToTopAndBottom = 0;
                    int pixelsToAddToLeftAndRight = 0;
                    int outputWidth = scene.Width;
                    int outputHeight = scene.Height;

                    if (objectToFind.Width > scene.Width)
                    {
                        int pixelDiffWidth = objectToFind.Width - scene.Width;
                        pixelsToAddToTopAndBottom = pixelDiffWidth / 2;
                        outputWidth = objectToFind.Width;
                    }

                    if (objectToFind.Height > scene.Height)
                    {
                        int pixelDiffHeight = objectToFind.Height - scene.Height;
                        pixelsToAddToLeftAndRight = pixelDiffHeight / 2;
                        outputHeight = objectToFind.Height;
                    }


                    Image<Gray, byte> newImage = null;
                    using (Bitmap bmp = new Bitmap(outputWidth, outputHeight))
                    {
                        newImage = new Image<Gray, byte>(bmp);
                    }


                    CvInvoke.CopyMakeBorder(scene, newImage, pixelsToAddToTopAndBottom, pixelsToAddToTopAndBottom, pixelsToAddToLeftAndRight, pixelsToAddToLeftAndRight, BorderType.Constant, new MCvScalar(255, 255, 255));
                    subjectImage = newImage;
                }
                else
                {
                    subjectImage = scene;
                }

                using (Image<Gray, float> result = subjectImage.MatchTemplate(objectToFind, TemplateMatchingType.CcorrNormed))
                {
                    double[] minValues, maxValues;
                    Point[] minLocations, maxLocations;
                    result.MinMax(out minValues, out maxValues, out minLocations, out maxLocations);

                    TemplateMatchResult tmResult = new TemplateMatchResult { SimilarityMax = maxValues[0], MatchPointMax = maxLocations[0], SimilarityMin = minValues[0], MatchPointMin = minLocations[0] };

                    using (Image<Gray, byte> subj = subjectImage.Convert<Gray, byte>())
                    using (Image<Gray, byte> templ = objectToFind.Convert<Gray, byte>())
                    using (Image<Gray, byte> xor = GetDiffImage(subj, templ, tmResult.MatchPointMax))
                    {
                        tmResult.XorMatch = WhitePixelRatio(xor);
                        return tmResult;
                    }

                }
            }
            catch (CvException ex)
            {
                _logger.LogDebug(ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Finds all matches of template in subject given a certain threshold. Uses opencv template matching
        /// </summary>
        /// <param name="scene"></param>
        /// <param name="objectToFind"></param>
        /// <param name="minimumMatchPercent">Minimum % simliarity to consider</param>
        /// <param name="maxMatches">maximum number of matches to return. may want to lower.</param>
        /// <returns>List of rectangles with their match percet</returns>
        public Dictionary<Rectangle, float> FindMatchingObjects(Image<Gray, byte> scene, Image<Gray, byte> objectToFind, float minimumMatchPercent = 0.9f, int maxMatches = 100)
        {

            Dictionary<Rectangle, float> allMatches = new Dictionary<Rectangle, float>();

            try
            {
                // template match on full size image
                using (Image<Gray, float> result = scene.MatchTemplate(objectToFind, TemplateMatchingType.CcorrNormed))
                {
                    /* 
                    // was used for debugging
                    double[] min, max;
                    Point[] pointMin, pointMax;
                    result.MinMax(out min, out max, out pointMin, out pointMax);
                    */

                    var allPercents = new Stack<float>(result.Data.Cast<float>().Distinct().OrderBy(f => f).ToArray());
                    var sortedDict = new Dictionary<Point, float>();

                    while (sortedDict.Count < 100 && allPercents.Count > 0)
                    {

                        // check each match and if it is above threshold, store the rect and the percent
                        var rows = result.Rows;
                        var cols = result.Cols;
                        var best = allPercents.Pop();
                        if (best < minimumMatchPercent) { break; }

                        for (var row = 0; row < rows; row++)
                        {
                            for (var col = 0; col < cols; col++)
                            {
                                var percent = result.Data[row, col, 0];
                                if (percent == best)
                                {
                                    sortedDict.Add(new Point(col, row), percent);
                                }
                            }
                        }
                    }

                    // now filter out overlapping
                    var keeping = new Dictionary<Rectangle, float>();
                    foreach (var match in sortedDict)
                    {
                        var matchRect = new Rectangle(match.Key, objectToFind.Size);
                        var okToKeep = true;
                        foreach (var rect in keeping)
                        {
                            if (matchRect.IntersectsWith(rect.Key))
                            {
                                okToKeep = false;
                                break;
                            }
                        }
                        if (okToKeep) { keeping.Add(matchRect, match.Value); }

                        if (keeping.Count > maxMatches) { break; }
                    }

                    sortedDict.Clear();

                    // now limit number of output
                    return keeping;
                }
            }
            catch (CvException ex)
            {
                _logger.LogDebug(ex.Message);
                return null;
            }
        }

        public Image<Gray, byte> GetCroppedSubject(Image<Gray, byte> scene, Image<Gray, byte> template, Point matchPoint)
        {
            Rectangle cropArea = new Rectangle(matchPoint, new Size(template.Width, template.Height));
            var cropped = scene.GetSubRect(cropArea);
            return cropped;

            /*  Not sure I need all of this. It's just making a copy and returning the copy.
            Emgu.CV.Image<Gray, byte> subjectCropped = subject.GetSubRect(cropArea);
            subjectCropped = subjectCropped.Copy();
            return subjectCropped;
             */
        }

        /// <summary>
        /// Places template over subject at a certain point in subject image and does an xor of that section
        /// </summary>
        /// <param name="subject"></param>
        /// <param name="template"></param>
        /// <param name="matchPoint"></param>
        /// <returns></returns>
        public Image<Gray, byte> GetDiffImage(Image<Gray, byte> subject, Image<Gray, byte> template, Point matchPoint)
        {
            using (Emgu.CV.Image<Gray, byte> subjectCropped = GetCroppedSubject(subject, template, matchPoint))
            {
                return subjectCropped.AbsDiff(template);
            }
        }

        /// <summary>
        /// Places template over subject at a certain point in subject image and does an xor of that section
        /// </summary>
        /// <param name="subject"></param>
        /// <param name="template"></param>
        /// <param name="matchPoint"></param>
        /// <returns></returns>
        public double SamePixelPercent(Image<Gray, byte> subject, Image<Gray, byte> template, Point matchPoint)
        {
            Rectangle cropArea = new Rectangle(matchPoint, new Size(template.Width, template.Height));
            Emgu.CV.Image<Gray, byte> subjectCropped = subject.GetSubRect(cropArea);
            subjectCropped = subjectCropped.Copy();

            Image<Gray, byte> newImg = template.CopyBlank();

            int rows = template.Data.GetLength(0);
            int cols = template.Data.GetLength(1);
            int totalPixels = rows * cols;

            int samePixels = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int templateData = template.Data[r, c, 0];
                    int subjectData = subjectCropped.Data[r, c, 0];
                    int diff = Math.Abs(templateData - subjectData);
                    if (diff < 128)
                    {
                        diff = 0;
                        samePixels++;
                    }
                    else
                    {
                        diff = 255;
                    }

                    newImg.Data[r, c, 0] = (byte)diff;
                }
            }

            double ratio = (double)samePixels / (double)totalPixels;
            newImg.Save(@"c:\imgtmp\newimg.bmp");
            //_logger.LogDebug("spp=" + ratio);
            return ratio;
        }

        /// <summary>
        /// Finds ratio of white to black pixels in an xor image.
        /// </summary>
        /// <param name="xorImage"></param>
        /// <returns></returns>
        public double WhitePixelRatio(Image<Gray, byte> xorImage)
        {
            int rows = xorImage.Data.GetLength(0);
            int cols = xorImage.Data.GetLength(1);

            /*
            int whitePixels = xorImage.CountNonzero()[0];

            int totalPixels = rows * cols;

            int blackPixels = totalPixels - whitePixels;

            double ratio = (double)whitePixels / (double)blackPixels;

            return ratio;
            */
            int whitePixels = 0;
            int blackPixels = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int data = xorImage.Data[r, c, 0];
                    if (data >= 128)
                    {
                        whitePixels++;
                    }
                    else
                    {
                        blackPixels++;
                    }
                }
            }

            //double ratio = (double)whitePixels / (double)blackPixels;
            double ratio = (double)whitePixels / (double)(rows * cols);
            return ratio;

        }

        /// <summary>
        /// Finds the percent of the image that is white.
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public double WhitePixelPercent(Image image)
        {
            Image<Gray, byte> cvImage = new Image<Gray, byte>((Bitmap)image);

            int whitePixels = cvImage.CountNonzero()[0];


            int rows = cvImage.Data.GetLength(0);
            int cols = cvImage.Data.GetLength(1);

            int totalPixels = rows * cols;



            return (double)whitePixels / (double)totalPixels;
        }


    }
}
