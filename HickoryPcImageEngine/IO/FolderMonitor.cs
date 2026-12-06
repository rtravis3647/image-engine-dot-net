using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HickoryPc.ImageEngine.IO
{

    /// <summary>
    /// Watches specified folder for new/changed/renamed files
    /// </summary>
    public class FolderMonitor : IDisposable
    {

        // read only - get the current watch folder
        public string WatchFolder { get; private set; }

        // read only - get the current watch filter
        public string WatchFilter { get; private set; }

        // set logger
        private static readonly Serilog.ILogger log = Serilog.Log.ForContext<FolderMonitor>();

        // events
        public delegate void FileHandler(FileInfo file);
        public event FileHandler OnFileAdded;
        public event FileHandler OnFileRemoved;

        private FileSystemWatcher _watcher;
        private Queue<FileInfo> _IncomingProcessQueue = new Queue<FileInfo>();

        public void Dispose()
        {
            _watcher.Dispose();
        }

        /// <summary>
        /// Adds a file to the queue if it does not exist
        /// </summary>
        /// <param name="fileToAdd">The file to add to the queue</param>
        /// <returns>Return true if file was added, false if not (if file exists in queue, false will be returned)</returns>
        private bool _addFileToQueue(FileInfo fileToAdd)
        {
            // check to make sure the file has not been added already since sometimes multiple events will fire for the same file
            foreach (FileInfo file in this._IncomingProcessQueue)
            {
                if (fileToAdd == file)
                {
                    return false;
                }
            }

            // make sure file acutally exists
            if (!fileToAdd.Exists) { return false; }

            return true;

        }


        private void _processWatchFolder(object source, FileSystemEventArgs e)
        {
            FileInfo queueFile = new FileInfo(e.FullPath);

            if (".pdf .tif .tiff .jpg .png".Contains(queueFile.Extension))
            {
                if (this._addFileToQueue(queueFile))
                {
                    // raise file added event
                    if (OnFileAdded != null)
                    {
                        OnFileAdded(queueFile);
                    }
                }
            }
        }

        private void _FileRemoved(object source, FileSystemEventArgs e)
        {

            List<FileInfo> list = _IncomingProcessQueue.ToList();
            FileInfo queueFile = new FileInfo(e.FullPath);

            if (".pdf .tif .tiff .jpg".Contains(queueFile.Extension))
            {

                int indexInQueue = list.FindIndex(f => f == queueFile);
                if (indexInQueue >= 0) { list.RemoveAt(indexInQueue); }

                _IncomingProcessQueue.Clear();

                foreach (FileInfo file in list)
                {
                    _IncomingProcessQueue.Enqueue(file);
                }

                if (OnFileRemoved != null)
                {
                    OnFileRemoved(queueFile);
                }
            }


        }

        private void _processExistingFiles()
        {
            string[] fileEntries = Directory.GetFiles(this.WatchFolder, "*");

            if (fileEntries.Count() > 0)
            {
                log.Debug("queueing existing files");

                foreach (string fileName in fileEntries)
                {
                    // add file to queue and notify caller
                    FileInfo queueFile = new FileInfo(fileName);
                    if (".pdf .tif .tiff .jpg".Contains(queueFile.Extension))
                    {
                        if (this._addFileToQueue(queueFile))
                        {
                            // raise file added event
                            if (OnFileAdded != null)
                            {
                                OnFileAdded(queueFile);
                            }
                        }
                    }
                }
            }
        }


        /// <summary>
        /// Stops watching the currrently watched folder;
        /// </summary>
        /// <returns></returns>
        public void StopWatching()
        {
            if (this._watcher != null)
            {
                this._watcher.Dispose();
            }
        }


        /// <summary>
        /// Start watching specified folder
        /// </summary>
        /// <param name="folder">The folder to watch. Will be created if not exists</param>
        /// <param name="watchFilter">The file type(s) to watch for. Defaults to PDF</param>
        /// <returns></returns>
        public void StartWatching(string folder)
        {
            if (String.IsNullOrEmpty(folder))
            {
                throw new ArgumentException("Missing Folder");
            }

            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }


            // using last write filter so we know file is done being written
            this._watcher = new FileSystemWatcher();
            this._watcher.Path = folder;
            //this._watcher.Filter = "";
            //this._watcher.NotifyFilter = NotifyFilters.CreationTime | NotifyFilters.FileName;


            // use .Changed here so that the file is finshed copying before we do anything with it
            //this._watcher.Changed += new FileSystemEventHandler(this._processWatchFolder);
            this._watcher.Renamed += new RenamedEventHandler(this._processWatchFolder);
            this._watcher.Created += new FileSystemEventHandler(this._processWatchFolder);
            this._watcher.Deleted += new FileSystemEventHandler(_FileRemoved);
            this._watcher.EnableRaisingEvents = true;

            // set class properties
            this.WatchFolder = folder;

            // add any existing files that match the watch filter to the queue
            _processExistingFiles();

        }

    }
}
