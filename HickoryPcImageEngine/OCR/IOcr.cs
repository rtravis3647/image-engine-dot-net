namespace HickoryPc.ImageEngine.OCR
{
    public interface IOcr
    {
        /// <summary>
        /// Corrects an page's orientation
        /// </summary>
        /// <param name="image"></param>
        void CorrectOrientation(System.Drawing.Image image);
    }
}
