using CsvHelper;
using CsvHelper.Configuration;
using PrintCostCalculator3d.Models.Files;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PrintCostCalculator3d.Utilities
{
    public class FileHelper
    {
        /// <summary>
        /// Source: https://stackoverflow.com/a/3822913/10083577
        /// </summary>
        /// <param name="sourcePath"></param>
        /// <param name="targetPath"></param>
        public static void CopyFilesRecursively(string sourcePath, string targetPath)
        {
            //Now Create all of the directories
            foreach (string dirPath in Directory.GetDirectories(sourcePath, "*", SearchOption.AllDirectories))
            {
                Directory.CreateDirectory(dirPath.Replace(sourcePath, targetPath));
            }

            //Copy all the files & Replaces any files with the same name
            foreach (string newPath in Directory.GetFiles(sourcePath, "*.*", SearchOption.AllDirectories))
            {
                File.Copy(newPath, newPath.Replace(sourcePath, targetPath), true);
            }
        }

        public static List<File3d> CsvToFiles(string fileName)
        {
            List<File3d> files = new();
            CsvConfiguration config = new(CultureInfo.InvariantCulture)
            {
                NewLine = Environment.NewLine,
                Delimiter =";",
                
            };
            using (var reader = new StreamReader(fileName))
            using (var csv = new CsvReader(reader, config))
            {
                csv.Context.RegisterClassMap<File3dCsvMapper>();
                IEnumerable<File3d> records = csv.GetRecords<File3d>();
                files = new(records);
            }

            return files;
        }
    }
}
