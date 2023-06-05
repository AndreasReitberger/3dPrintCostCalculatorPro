using System.IO;

namespace PrintCostCalculator3d.Utilities
{
    public static class StlFileHelper
    {
        /// <summary>
        /// A function to calculate the volume out of a stl file
        /// Source: https://github.com/Kennocke/STL-Calculate/blob/master/Calculate%20C%23/Program.cs
        /// </summary>
        /// <param name="filePath"></param>
        /// <returns></returns>
        public static double CalculateVolume(string filePath)
        {
            double[] normal = new double[3];
            double[] vertex1 = new double[3];
            double[] vertex2 = new double[3];
            double[] vertex3 = new double[3];
            ushort count;
            double sum = 0;

            using BinaryReader reader = new(File.Open(filePath, FileMode.Open));
            reader.BaseStream.Seek(84, SeekOrigin.Begin);
            while (reader.BaseStream.Position != reader.BaseStream.Length)
            {
                for (int i = 0; i < 3; i++) normal[i] = reader.ReadSingle();
                for (int i = 0; i < 3; i++) vertex1[i] = reader.ReadSingle();
                for (int i = 0; i < 3; i++) vertex2[i] = reader.ReadSingle();
                for (int i = 0; i < 3; i++) vertex3[i] = reader.ReadSingle();
                count = reader.ReadUInt16();
                sum += ((((-1) * vertex3[0] * vertex2[1] * vertex1[2]) + vertex2[0] * vertex3[1] * vertex1[2] + vertex3[0] * vertex1[1] * vertex2[2] - vertex1[0] * vertex3[1] * vertex2[2] - vertex2[0] * vertex1[1] * vertex3[2] + vertex1[0] * vertex2[1] * vertex3[2]) / 6);
            }
            sum /= 1000;
            return Math.Round(sum, 2);
        }
    }
}
