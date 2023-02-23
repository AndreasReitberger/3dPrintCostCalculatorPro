using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace PrintCostCalculator3d.Converters
{
    public sealed class ByteArrayToImageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            /*
            if (value is not byte[] imageAsBytes)
            {

                return null;
            }
            var image = Image.FromStream(new MemoryStream(imageAsBytes));
            return image;
            */

            if (value is not byte[] imageAsBytes)
            {
                return null;
            }
            else if (imageAsBytes.Length == 0)
                return null;

            BitmapImage image = new();
            using (MemoryStream memStream = new(imageAsBytes))
            {
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = memStream;
                image.EndInit();
                //image.SetSource(memStream);
            }
            return image;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
