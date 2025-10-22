using System;

namespace HickoryPc.ImageEngine.Extractors
{
    [Serializable]
    class ImageExtractionException : Exception
    {
        /// <summary>
        /// Just create the exception
        /// </summary>
        public ImageExtractionException() : base() { }

        /// <summary>
        /// Create the exception with description
        /// </summary>
        /// <param name="message">Exception description</param>
        public ImageExtractionException(String message) : base(message) { }

        /// <summary>
        /// Create the exception with description and inner cause
        /// </summary>
        /// <param name="message">Exception description</param>
        /// <param name="innerException">Exception inner cause</param>
        public ImageExtractionException(String message, Exception innerException) : base(message, innerException) { }
    }
}
