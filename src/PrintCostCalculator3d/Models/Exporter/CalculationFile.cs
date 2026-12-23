using AndreasReitberger.Print3d.Core.Enums;
using AndreasReitberger.Print3d.SQLite;
using PrintCostCalculator3d.Utilities;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace PrintCostCalculator3d.Models.Exporter;

public static class CalculationFile
{
    // Keep the existing .3dcx envelope for file compatibility. It is not a security boundary.
    private static DES CreateLegacyFormat()
    {
        var algorithm = DES.Create();
        algorithm.Key = Encoding.ASCII.GetBytes("64bitPas");
        algorithm.IV = Encoding.ASCII.GetBytes("U4fRwU^K");
        return algorithm;
    }

    public static bool EncryptAndSerialize(string filename, Calculation3dEnhanced calculation)
    {
        calculation.UpdateInputs();
        using var algorithm = CreateLegacyFormat();
        using var stream = File.Create(filename);
        using var output = new CryptoStream(stream, algorithm.CreateEncryptor(), CryptoStreamMode.Write);
        new XmlSerializer(typeof(Calculation3dEnhanced)).Serialize(output, calculation);
        return true;
    }

    public static Calculation3dEnhanced DecryptAndDeserialize(string filename) =>
        DecryptAndDeserializeArray(filename).Single();

    public static Calculation3dEnhanced[] DecryptAndDeserializeArray(string filename)
    {
        using var stream = File.OpenRead(filename);
        using var algorithm = CreateLegacyFormat();
        using var input = new CryptoStream(stream, algorithm.CreateDecryptor(), CryptoStreamMode.Read);
        using var reader = XmlReader.Create(input, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
        var root = XElement.Load(reader);
        return root.Name.LocalName switch
        {
            "Calculation3d" or "Calculation3dEnhanced" => [Read(root)],
            "ArrayOfCalculation3d" or "ArrayOfCalculation3dEnhanced" => root.Elements().Select(Read).ToArray(),
            _ => throw new InvalidDataException("Unknown calculation format.")
        };
    }

    private static Calculation3dEnhanced Read(XElement root)
    {
        bool legacy = root.Name == "Calculation3d";
        if (legacy)
        {
            root.Name = nameof(Calculation3dEnhanced);
            foreach (var item in root.Descendants("Item").Where(x => x.Value == "File"))
                item.Value = nameof(CalculationAttributeItem.Default);
        }
        // XElement's reader cannot decode the embedded printer and material images.
        using var reader = new StringReader(root.ToString(SaveOptions.DisableFormatting));
        var result = (Calculation3dEnhanced)new XmlSerializer(typeof(Calculation3dEnhanced)).Deserialize(reader)!;
        if (legacy)
        {
            foreach (var node in root.Element("WorkSteps")?.Elements("Workstep") ?? [])
            {
                using var stepReader = node.CreateReader();
                var step = (Workstep)new XmlSerializer(typeof(Workstep)).Deserialize(stepReader)!;
                if (result.WorkstepUsages.Any(u => u.WorkstepId == step.Id)) continue;
                var duration = root.Element("WorkStepDurations")?.Elements()
                    .FirstOrDefault(d => (Guid?)d.Element("WorkstepId") == step.Id);
                double hours = (double?)duration?.Element("Duration") ?? (double?)node.Element("Duration") ?? 0;
                var parameter = new WorkstepUsageParameter
                {
                    ParameterType = step.CalculationType == CalculationType.PerHour
                        ? WorkstepUsageParameterType.Duration : WorkstepUsageParameterType.Quantity,
                    Value = Math.Max(1, (int?)node.Element("Quantity") ?? 1) * (hours > 0 ? hours : 1)
                };
                result.WorkstepUsages.Add(new WorkstepUsage
                {
                    CalculationId = result.Id, Workstep = step, WorkstepId = step.Id,
                    UsageParameter = parameter, UsageParameterId = parameter.Id
                });
            }
        }
        result.RestoreInputs();
        result.Recalculate();
        return result;
    }
}
