using Emgu.CV;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System;
using System.Drawing;


namespace HickoryPc.ImageEngine
{
    class EMGUMatch
    {
        private static readonly Serilog.ILogger log = Serilog.Log.ForContext<EMGUMatch>();

        public bool MatchTest(Bitmap subjectImage, Bitmap templateImage, Double matchPercent)
        {
            Image<Bgr, Byte> subject = subjectImage.ToImage<Bgr, Byte>();
            Image<Bgr, Byte> template = templateImage.ToImage<Bgr, Byte>();

            return _DoMatch(subject, template, matchPercent);
        }

        public bool MatchTest(string subjectImageFile, string templateImageFile, Double matchPercent)
        {
            Image<Bgr, byte> subject = new Image<Bgr, Byte>(subjectImageFile);
            Image<Bgr, byte> template = new Image<Bgr, Byte>(templateImageFile);

            return _DoMatch(subject, template, matchPercent);
        }

        public TemplateMatchResult GetSimilarity(Bitmap subjectImage, Bitmap templateImage)
        {
            Image<Bgr, Byte> subject = subjectImage.ToImage<Bgr, Byte>();
            Image<Bgr, Byte> template = templateImage.ToImage<Bgr, Byte>();
            return GetSimilarity(subject, template);
        }

        public TemplateMatchResult GetSimilarity(string subjectImageFile, string templateImageFile)
        {
            Image<Bgr, Byte> subject = new Image<Bgr, Byte>(subjectImageFile);
            Image<Bgr, Byte> template = new Image<Bgr, Byte>(templateImageFile);
            return GetSimilarity(subject, template);
        }

        public TemplateMatchResult GetSimilarity(Image<Bgr, byte> subject, Image<Bgr, byte> template)
        {
            try
            {
                using (Image<Gray, float> result = subject.MatchTemplate(template, Emgu.CV.CvEnum.TemplateMatchingType.CcorrNormed))
                {
                    double[] minValues, maxValues;
                    Point[] minLocations, maxLocations;
                    result.MinMax(out minValues, out maxValues, out minLocations, out maxLocations);
                    TemplateMatchResult tmResult = new TemplateMatchResult { SimilarityMax = maxValues[0], MatchPointMax = maxLocations[0], SimilarityMin = minValues[0], MatchPointMin = minLocations[0] };
                    Image<Gray, byte> xor = GetXorImage(subject.Convert<Gray, byte>(), template.Convert<Gray, byte>(), tmResult.MatchPointMax);
                    tmResult.XORImage = xor;
                    tmResult.XorMatch = WhitePixelPercent(xor);
                    return tmResult;
                }
            }
            catch (CvException ex)
            {
                log.Debug(ex.Message);
                return null;
            }
        }

        public Image<Gray, byte> GetXorImage(Image<Gray, byte> subject, Image<Gray, byte> template, Point matchPoint)
        {
            Rectangle cropArea = new Rectangle(matchPoint, new Size(template.Width, template.Height));
            Emgu.CV.Image<Gray, byte> subjectCropped = subject.GetSubRect(cropArea);

            return subjectCropped.Xor(template);
        }

        public double WhitePixelPercent(Image<Gray, byte> xorImage)
        {
            int rows = xorImage.Data.GetLength(0);
            int cols = xorImage.Data.GetLength(1);
            int whitePixels = 0;
            int blackPixels = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (xorImage.Data[r, c, 0] == 255)
                    {
                        whitePixels++;
                    }
                    else
                    {
                        blackPixels++;
                    }
                }
            }

            return (double)whitePixels / (double)blackPixels;
        }

        private bool _DoMatch(Image<Bgr, byte> subject, Image<Bgr, byte> template, Double matchPercent)
        {
            TemplateMatchResult result = GetSimilarity(subject, template);

            return result.SimilarityMax >= matchPercent;
        }
    }
}
