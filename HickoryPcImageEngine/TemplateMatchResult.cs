using System;

namespace HickoryPc.ImageEngine
{
    public class TemplateMatchResult
    {
        public double SimilarityMax;
        public System.Drawing.Point MatchPointMax;

        public double SimilarityMin;
        public System.Drawing.Point MatchPointMin;

        public Emgu.CV.Image<Emgu.CV.Structure.Gray, Byte> XORImage;

        /// <summary>
        /// The percent of white pixels after an xor operation at the closest match point. The lower the number, the closer the match
        /// </summary>
        public double XorMatch { get; set; }

        /// <summary>
        /// The percent of non-white pixels that match from template to subject
        /// </summary>
        public double NonWhiteMatchPercent { get; set; }
    }
}
