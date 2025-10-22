using System;

namespace HickoryPc.ImageEngine.OCR
{
    public struct OCRPage
    {
        public String FileName { get; set; }
        public string Text { get; set; }

        public string OriginalText { get; set; }
        public string OriginalFileName { get; set; }
        public int OriginalPageNumber { get; set; }
    }
}
