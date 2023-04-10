using System.IO;

namespace PrintCostCalculator3d.Utilities
{
    public static class StringHelper
    {
        /// <summary>
        /// Removes invalid chars from a filename
        /// Source: https://stackoverflow.com/a/23182807
        /// License: https://creativecommons.org/licenses/by-sa/4.0/
        /// Changed: No
        /// </summary>
        /// <param name="filename"></param>
        /// <returns>Cleaned string without invalid chars</returns>
        public static string ReplaceInvalidChars(string filename)
        {
            return string.Join("_", filename.Split(Path.GetInvalidFileNameChars()));
        }
    }
}
