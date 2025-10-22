using System;
using System.IO;
using Microsoft.Extensions.Logging;

namespace HickoryPc.ImageEngine
{

    public abstract class MultipleImageFile : IDisposable
    {
        // logger
        private ILogger<MultipleImageFile> _logger;

        public FileInfo File { get; protected set; }
        public string OriginalFilename { get; protected set; }

        public abstract int PageCount { get; protected set; }

        protected MultipleImageFile(string fileName,ILogger<MultipleImageFile> logger)
        {
            _logger = logger;
            File = new FileInfo(fileName);
            if (!File.Exists)
            {
                throw new FileNotFoundException(fileName + " could not be found.");
            }
            OriginalFilename = fileName;
        }

        public abstract void Dispose();

        public abstract BitmapBytes GetPage(int pageNumber);
    }


}
