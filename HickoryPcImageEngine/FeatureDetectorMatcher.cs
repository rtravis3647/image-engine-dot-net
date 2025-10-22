using Emgu.CV;
using Emgu.CV.Features2D;
using Emgu.CV.Structure;
using Emgu.CV.Util;
using System;
using System.Drawing;
using System.Linq;
using Microsoft.Extensions.Logging;


namespace HickoryPc.ImageEngine
{
    class FeatureDetectorMatcher : IDisposable
    {
        private ILogger<FeatureDetectorMatcher> _logger;
        private ORB _orbDetector = new ORB(500);

        public FeatureDetectorMatcher(ILogger<FeatureDetectorMatcher> logger)
        {
            _logger = logger;
        }
        
        public void FindHomography(Bitmap obj, Bitmap scene)
        {

            throw new NotImplementedException("Not complete");

            /*

            // must be one because we are using brute force matcher with cross check
            const int numberOfNearestNeighbors = 1;

            // to filter out wrong matches. The lower the number, the better the match. Increase for more matches, decrease for more accuacy
            int minimumDistance = 35;

            using (Image<Gray, byte> cvScene = new Image<Gray, byte>(scene))
            using (Image<Gray, byte> cvObject = new Image<Gray, byte>(obj))
            using (UMat sceneDescriptors = new UMat())
            using (UMat objectDescriptors = new UMat())
            using (VectorOfKeyPoint scenePoints = new VectorOfKeyPoint())
            using (VectorOfKeyPoint objectPoints = new VectorOfKeyPoint())
            using (UMat homography = new UMat())
            using (BFMatcher matcher = new BFMatcher(DistanceType.Hamming, true))
            using (VectorOfVectorOfDMatch vvDMatch = new VectorOfVectorOfDMatch())
            {
                _orbDetector.DetectRaw(cvScene, scenePoints);
                _orbDetector.DetectRaw(cvObject, objectPoints);
                _orbDetector.Compute(cvScene, scenePoints, sceneDescriptors);
                _orbDetector.Compute(cvObject, objectPoints, objectDescriptors);

                matcher.Add(sceneDescriptors);

                // null = no mask, use whole image
                matcher.KnnMatch(objectDescriptors, vvDMatch, numberOfNearestNeighbors, null);

                float distance = 0;
                
                var matches = vvDMatch.ToArrayOfArray();
                var rows = matches.Count();

                for (int i = 0; i < rows; i++)
                {
                    distance = matches[i][0].Distance;
                    if (distance != -1 && distance < minimumDistance)
                    {

                    }
                }



                Emgu.CV.CvInvoke.FindHomography(objectPoints, scenePoints, homography, Emgu.CV.CvEnum.HomographyMethod.Ransac, 5);
                
            }
            */


        }


        /// <summary>
        /// Gets an images decscriptors using ORB
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        public UMat GetORBDescriptors(Image<Gray, byte> image)
        {
            UMat descriptors = new UMat();
            using (VectorOfKeyPoint imagePoints = new VectorOfKeyPoint())
            {
                _orbDetector.DetectRaw(image, imagePoints);
                _orbDetector.Compute(image, imagePoints, descriptors);
                //_orbDetector.DetectAndCompute(image, null, imagePoints, descriptors, false);
            }
            return descriptors;
        }

        /// <summary>
        /// Uses ORB and brute force matcher to determine a percent similarity between 2 images
        /// </summary>
        /// <param name="imageToFind"></param>
        /// <param name="imageToSearch"></param>
        /// <returns></returns>
        public double CompareImagesORB(Image<Gray, byte> imageToFind, Image<Gray, byte> imageToSearch)
        {
            // must be one because we are using brute force matcher with cross check
            const int numberOfNearestNeighbors = 1;

            // to filter out wrong matches. The lower the number, the better the match. Increase for more matches, decrease for more accuacy
            int minimumDistance = 35;

            // get descriptors for both images
            using (UMat imageToFindDescriptors = GetORBDescriptors(imageToFind))
            using (UMat imageToSearchDescriptors = GetORBDescriptors(imageToSearch))
            using (BFMatcher matcher = new BFMatcher(DistanceType.Hamming, true))
            using (VectorOfVectorOfDMatch vvDMatch = new VectorOfVectorOfDMatch())
            {
                matcher.Add(imageToSearchDescriptors);

                // null = no mask, use whole image
                matcher.KnnMatch(imageToFindDescriptors, vvDMatch, numberOfNearestNeighbors, null);

                int totalMatches = 0;

                var matches = vvDMatch.ToArrayOfArray();
                var rows = matches.Count();

                for (int i = 0; i < rows; i++)
                {
                    var distance = matches[i][0].Distance;
                    if (distance != -1 && distance < minimumDistance) totalMatches++;
                }
                return ((double)totalMatches / (double)imageToSearchDescriptors.Rows) * 100;
            }
        }

        /// <summary>
        /// Uses ORB and brute force matcher to determine a percent similarity
        /// </summary>
        /// <param name="imageToFind"></param>
        /// <param name="imageToSearch"></param>
        /// <returns></returns>
        public double CompareDescriptorsORB(UMat imageToFindDescriptors, UMat imageToSearchDescriptors)
        {

            if (imageToFindDescriptors == null || imageToSearchDescriptors == null)
            {
                return 0;
            }

            try
            {

                // must be one because we are using brute force matcher with cross check
                const int numberOfNearestNeighbors = 1;

                // to filter out wrong matches. The lower the number, the better the match. Increase for more matches, decrease for more accuacy
                int minimumDistance = 45;

                using (BFMatcher matcher = new BFMatcher(DistanceType.Hamming, true))
                using (VectorOfVectorOfDMatch vvDMatch = new VectorOfVectorOfDMatch())
                {

                    matcher.Add(imageToSearchDescriptors);
                    matcher.KnnMatch(imageToFindDescriptors, vvDMatch, numberOfNearestNeighbors, null);
                    var matches = vvDMatch.ToArrayOfArray();
                    var rows = matches.Count();
                    float distance = 0;
                    int totalMatches = 0;
                    float totalDistance = 0;
                    float totalMatched = 0;

                    for (int i = 0; i < rows; i++)
                    {
                        if (matches[i].Length != 0)
                        {
                            distance = matches[i][0].Distance;
                            totalDistance += distance;
                            totalMatched += 1;
                            if (distance != -1 && distance < minimumDistance) totalMatches++;
                        }
                    }
                    return (double)totalMatches / (double)imageToSearchDescriptors.Rows;
                }
            }
            catch (CvException ex)
            {
                _logger.LogTrace(ex, "Exception in CompareDescriptorsOrb");
                return 0;
            }
        }



        public void Dispose()
        {
            _orbDetector.Dispose();
        }

    }
}
