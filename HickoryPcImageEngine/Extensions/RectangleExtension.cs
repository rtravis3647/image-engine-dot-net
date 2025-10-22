using System.Drawing;

namespace HickoryPc.ImageEngine.Extensions
{
    public static class RectangleExtension
    {
        /// <summary>
        /// Increase/Decrease X,Y,Width, and Height by specified amount. &lt; 1.0 will shrink, %gt 1.0 will grow
        /// </summary>
        public static System.Drawing.Rectangle ResizeBy(this Rectangle rect, double percent)
        {
            Point location = new Point((int)(rect.X * percent), (int)(rect.Y * percent));
            Size size = new Size((int)(rect.Width * percent), (int)(rect.Height * percent));
            return new Rectangle(location, size);
        }

    }
}
