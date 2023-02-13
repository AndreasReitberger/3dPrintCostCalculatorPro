using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace PrintCostCalculator3d.Utilities
{
    public static class ImageHelper
    {
        #region Metods
        public static byte[] GetBytesFromImage(string imageFilePath)
        {
            using MemoryStream ms = new();
            Image img = Image.FromFile(imageFilePath);
            img.Save(ms, ImageFormat.Png);

            return ms.ToArray();
        }
        #endregion
    }
}
