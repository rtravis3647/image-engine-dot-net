using System;
using System.Collections.Generic;

namespace HickoryPc.ImageEngine.IO
{
    public class FileListEventArgs : EventArgs
    {
        public List<string> FileList { get; set; }
    }
}
