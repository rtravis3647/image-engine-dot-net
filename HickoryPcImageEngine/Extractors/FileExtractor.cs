using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace HickoryPc.ImageEngine.Extractors
{

    public abstract class FileExtractor : IDisposable
    {
        // logger
        protected static readonly Serilog.ILogger log = Serilog.Log.ForContext<FileExtractor>();

        #region Events
        /// <summary>
        /// Fired each time a page is extracted
        /// </summary>
        public event ExtractProgressEventHandler PageExtracted;

        /// <summary>
        /// Fired when extraction has started
        /// </summary>
        public event Action ExtractionStarted;

        /// <summary>
        /// Fired when extraction is complete
        /// </summary>
        public event Action ExtractionComplete;
        #endregion

        /// <summary>
        /// Gets the state of the extraction process
        /// </summary>
        public ExtractionState ExtractionState { get; protected set; }

        /// <summary>
        /// The number of pages in the file.
        /// </summary>
        public int TotalPages { get; protected set; }

        /// <summary>
        /// Number of pages extracted so far
        /// </summary>
        public int ExtractedTotalPages { get; protected set; }

        protected FileInfo _file { get; set; }
        protected ConcurrentQueue<string> _extractedFiles = new ConcurrentQueue<string>();

        public abstract void Dispose();

        /// <summary>
        /// Extracts a multiple page file
        /// </summary>
        /// <param name="file"></param>
        protected FileExtractor(FileInfo file)
        {
            Initialize(file);
        }

        /// <summary>
        /// Extracts a multiple page file
        /// </summary>
        /// <param name="fileName"></param>
        protected FileExtractor(string fileName)
        {
            Initialize(new FileInfo(fileName));
        }

        /// <summary>
        /// Initialize the class
        /// </summary>
        /// <param name="file"></param>
        private void Initialize(FileInfo file)
        {
            if (!file.Exists) { throw new FileNotFoundException(file.FullName + " could not be found."); }
            _file = file;
            ExtractionState = ExtractionState.NotStarted;
            ExtractedTotalPages = 0;
        }

        /// <summary>
        /// Set the total number of pages. Called on initialization
        /// </summary>
        abstract protected void SetTotalPages();

        /// <summary>
        /// Extracts images from the file
        /// </summary>
        /// <param name="startPage"></param>
        /// <param name="lastPage"></param>
        /// <returns></returns>
        public List<string> ExtractPages(int startPage, int lastPage)
        {
            if (startPage < 1) { throw new ArgumentOutOfRangeException("Start page must be greater than or equal to 1"); }
            if (lastPage < 0 || lastPage > TotalPages) { throw new ArgumentOutOfRangeException("Last page must be less than or equal to total pages."); }

            OnExtractionStart();
            var files = DoPageExtraction(startPage, lastPage);
            OnExtractionComplete();
            return files;
        }

        /// <summary>
        /// Extracts images from the file async.
        /// </summary>
        /// <param name="startPage"></param>
        /// <param name="lastPage"></param>
        /// <returns></returns>
        public async Task<List<string>> ExtractPagesAsync(int startPage, int lastPage)
        {
            return await Task.Run(() =>
            {
                return ExtractPages(startPage, lastPage);
            });
        }

        /// <summary>
        /// Performs the actual extraction. Should call OnPageExtracted each page extracted;
        /// </summary>
        /// <param name="StartPage"></param>
        /// <param name="lastPage"></param>
        /// <returns></returns>
        protected abstract List<string> DoPageExtraction(int StartPage, int lastPage);


        /// <summary>
        /// Extracts all pages.
        /// </summary>
        /// <returns></returns>
        public List<string> ExtractAllPages()
        {
            return ExtractPages(1, TotalPages);
        }

        /// <summary>
        /// Extracts all pages async
        /// </summary>
        /// <returns></returns>
        public async Task<List<string>> ExtractAllPagesAsync()
        {
            return await ExtractPagesAsync(1, TotalPages);
        }

        /// <summary>
        /// Extracts one page.
        /// </summary>
        /// <param name="pageNumber"></param>
        /// <returns></returns>
        public string ExtractOnePage(int pageNumber)
        {
            List<string> files = ExtractPages(pageNumber, pageNumber);
            if (files == null || !(files.Count > 0)) { throw new ImageExtractionException("Page could not be exracted"); }
            return files[0];
        }

        /// <summary>
        /// Extracts one page async.
        /// </summary>
        /// <param name="pageNumber"></param>
        /// <returns></returns>
        public async Task<string> ExtractOnePageAsync(int pageNumber)
        {
            return await Task.Run(() =>
            {
                return ExtractOnePage(pageNumber);
            });
        }


        /// <summary>
        /// Shows extraction progress on main progress bar. Uses directory count to determine percent
        /// </summary>
        /// <param name="progress"></param>
        protected virtual void OnPageExtracted(string fileAdded)
        {
            var info = new FileInfo(fileAdded);
            int filesInDirectory = info.Directory.GetFiles().Length;
            double progress = (double)filesInDirectory / (double)TotalPages;

            if (PageExtracted != null) { PageExtracted(progress, info.FullName); }

            _extractedFiles.Enqueue(info.FullName);
        }

        /// <summary>
        /// Shows extraction progress on main progress bar. Uses directory count to determine percent
        /// </summary>
        /// <param name="progress"></param>
        protected virtual void OnPageExtracted(object sender, FileSystemEventArgs e)
        {
            var info = new FileInfo(e.FullPath);
            int filesInDirectory = info.Directory.GetFiles().Length;
            double progress = (double)filesInDirectory / (double)TotalPages;

            if (PageExtracted != null) { PageExtracted(progress, info.FullName); }

            _extractedFiles.Enqueue(info.FullName);
        }


        /// <summary>
        /// Fired when extraction is complete
        /// </summary>
        protected virtual void OnExtractionComplete()
        {
            ExtractionState = ExtractionState.Complete;
            if (ExtractionComplete != null) { ExtractionComplete(); }
        }

        /// <summary>
        /// Fired when extraction is started
        /// </summary>
        protected virtual void OnExtractionStart()
        {
            ExtractionState = ExtractionState.Extracting;
            if (ExtractionStarted != null) { ExtractionStarted(); }
        }

    }


}
