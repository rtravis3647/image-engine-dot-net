using System;
using System.Collections.Generic;
using System.IO;

namespace HickoryPc.ImageEngine.IO
{
    public static class FileHelper
    {

        public static string GetTempFileWithExtension(string extension)
        {
            var path = FileHelper.TempDir;
            var fileName = Guid.NewGuid().ToString() + "." + extension;
            return Path.Combine(path, fileName);
        }

        /// <summary>
        /// Gets a temp folder for just our app.
        /// </summary>
        /// <returns></returns>
        public static string TempDir
        {
            get
            {
                string tempDir = Path.GetTempPath();
                string applicationName = "CCGImageEngine";
                string applicationTempDir = Path.Combine(tempDir, applicationName);

                // creates directory if not exists
                Directory.CreateDirectory(applicationTempDir);

                return applicationTempDir;
            }
        }

        /// <summary>
        /// Attempts to remove all files in our application's own temp dir
        /// </summary>
        public static void CleanTempDir()
        {
            CleanDir(FileHelper.TempDir);
        }

        /// <summary>
        /// Remove all files from a directory
        /// </summary>
        public static void CleanDir(string dir)
        {
            DirectoryInfo dirInfo = new DirectoryInfo(dir);
            if (dirInfo.Exists)
            {
                try
                {
                    foreach (System.IO.FileInfo file in dirInfo.GetFiles()) { file.Delete(); }
                    foreach (System.IO.DirectoryInfo subDirectory in dirInfo.GetDirectories()) { subDirectory.Delete(true); }
                }
                catch (IOException)
                {
                    // if there is an IO exception, just move on
                }
            }
        }

        public static List<string> MoveListToDir(List<string> filesToMove, string destinationDir)
        {
            // create destination if not exists
            Directory.CreateDirectory(destinationDir);

            // create list for output
            List<string> movedFileList = new List<string>();

            if (filesToMove != null && filesToMove.Count > 0)
            {
                foreach (string file in filesToMove)
                {
                    FileInfo fileInfo = new FileInfo(file);
                    string destFile = destinationDir + @"\" + fileInfo.Name;
                    File.Move(fileInfo.FullName, destFile);
                    movedFileList.Add(destFile);
                }
            }

            return movedFileList;
        }
    }
}
