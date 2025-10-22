using System;
using System.Drawing;

namespace HickoryPc.ImageEngine
{
    class ImageRectangle
    {
        public bool DrawingStarted = false;
        public Point StartPoint;
        public Point EndPoint;
        public Color Color = Color.Red;

        public void StartDrawing(Point start)
        {
            this.StartPoint = start;
            this.EndPoint = start;
            this.DrawingStarted = true;
        }

        public void StopDrawing(Point stop)
        {
            this.EndPoint = stop;
            this.DrawingStarted = false;
        }

        /// <summary>
        /// Gets the rectangle at it's original scale
        /// </summary>
        /// <returns></returns>
        public Rectangle GetRect()
        {
            Point p1 = this.StartPoint;
            Point p2 = this.EndPoint;

            return new Rectangle(
                Math.Min(p1.X, p2.X),
                Math.Min(p1.Y, p2.Y),
                Math.Abs(p1.X - p2.X),
                Math.Abs(p1.Y - p2.Y)
                );
        }

        public Rectangle GetRect(float scale)
        {
            return GetRect((decimal)scale);
        }

        /// <summary>
        /// Returns the rectange at a particular scale
        /// </summary>
        /// <param name="scalePercent"></param>
        /// <returns></returns>
        public Rectangle GetRect(decimal scalePercent)
        {
            Point p1 = this.StartPoint;
            Point p2 = this.EndPoint;

            p1.X = (int)(p1.X * scalePercent);
            p1.Y = (int)(p1.Y * scalePercent);

            p2.X = (int)(p2.X * scalePercent);
            p2.Y = (int)(p2.Y * scalePercent);

            return new Rectangle(
                Math.Min(p1.X, p2.X),
                Math.Min(p1.Y, p2.Y),
                Math.Abs(p1.X - p2.X),
                Math.Abs(p1.Y - p2.Y)
                );
        }


    }
}
