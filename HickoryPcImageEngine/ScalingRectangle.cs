using System.Drawing;


namespace HickoryPc.ImageEngine
{
    class ScalingRectangle : ImageRectangle
    {

        public ScalingRectangle()
        {
        }

        public void SetRect(Rectangle rect)
        {
            StartPoint = new Point(rect.X, rect.Y);
            EndPoint = new Point(rect.Right, rect.Bottom);
        }

        public void Resize(decimal scaleFactor)
        {
            Resize((float)scaleFactor);
        }

        public void Resize(float scaleFactor)
        {
            this.StartPoint.X = (int)(this.StartPoint.X / scaleFactor);
            this.StartPoint.Y = (int)(this.StartPoint.Y / scaleFactor);
            this.EndPoint.X = (int)(this.EndPoint.X / scaleFactor);
            this.EndPoint.Y = (int)(this.EndPoint.Y / scaleFactor);
        }

        public bool ContainsLine(ScalingLine line)
        {
            return ContainsLine(line.GetLine());
        }

        public bool ContainsLine(Line line)
        {
            Rectangle rect = GetRect();
            return rect.Contains(line.Start) || rect.Contains(line.End);
        }
    }

}
