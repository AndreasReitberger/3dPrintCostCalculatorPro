using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PrintCostCalculator3d.Utilities
{
    public static class ImageResizer
    {
        #region Methods
        public static byte[] ResizeImage(byte[] imageData, float width, float height = -1)
        {
            using MemoryStream ms = new(imageData, 0, imageData.Length);
            using Image originalImage = Image.FromStream(ms);

            bool landscape = originalImage.Width >= originalImage.Height;
            float ratio = Convert.ToSingle((float)originalImage.Width / (float)originalImage.Height);

            if (height <= -1)
            {
                if (landscape)
                    height = width / ratio;
                else
                    height = width * ratio;
            }
            else if (width <= -1)
            {
                if (landscape)
                    width = height / ratio;
                else
                    width = height * ratio;
            }

            using Bitmap b = new(originalImage, new Size((int)width, (int)height));
            using MemoryStream ms2 = new();

            b.Save(ms2, System.Drawing.Imaging.ImageFormat.Png);
            return ms2.ToArray();
        }
        #endregion
    }
}
