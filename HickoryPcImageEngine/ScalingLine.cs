using System.Drawing;


namespace HickoryPc.ImageEngine
{
    public class ScalingLine
    {
        public Point Start;
        public Point End;
        public Color Color;
        public bool DrawingStarted;

        public ScalingLine()
        {
            Color = Color.Green;
        }

        public void ScaleUp(decimal scaleFactor)
        {
            Start.X = (int)((decimal)Start.X / scaleFactor);
            Start.Y = (int)((decimal)Start.Y / scaleFactor);
            End.X = (int)((decimal)End.X / scaleFactor);
            End.Y = (int)((decimal)End.Y / scaleFactor);
        }

        public void ScaleDown(decimal scaleFactor)
        {
            Start.X = (int)(Start.X * scaleFactor);
            Start.Y = (int)(Start.Y * scaleFactor);
            End.X = (int)(End.X * scaleFactor);
            End.Y = (int)(End.Y * scaleFactor);
        }

        public void SetLine(Line line)
        {
            this.Start = line.Start;
            this.End = line.End;
        }

        public Line GetLine()
        {
            return GetLine(1m);
        }

        public Line GetLine(float scalePercent)
        {
            return GetLine((decimal)scalePercent);
        }

        public Line GetLine(decimal scalePercent)
        {
            Point p1 = Start;
            Point p2 = End;

            p1.X = (int)(p1.X * scalePercent);
            p1.Y = (int)(p1.Y * scalePercent);

            p2.X = (int)(p2.X * scalePercent);
            p2.Y = (int)(p2.Y * scalePercent);

            return new Line { Start = p1, End = p2 };
        }
    }
}
