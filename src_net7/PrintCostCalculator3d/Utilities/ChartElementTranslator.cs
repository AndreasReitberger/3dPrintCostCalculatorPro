using AndreasReitberger.Print3d.Enums;
using AndreasReitberger.Print3d.Utilities;
using PrintCostCalculator3d.Resources.Localization;
using System;
using System.Collections.ObjectModel;

namespace PrintCostCalculator3d.Utilities
{
    public static class ChartElementTranslator
    {
        public static ObservableCollection<Calculation3dChartItem> TranslateCostElementNames(ObservableCollection<Calculation3dChartItem> source)
        {
            ObservableCollection<Calculation3dChartItem> translatedCollection = new();
            try
            {
                foreach (Calculation3dChartItem element in source)
                {

                    string value = element.Name.ToLower();
                    if (string.IsNullOrEmpty(value))
                    {
                        translatedCollection.Add(element);
                        continue;
                    }
                    element.Name = value switch
                    {
                        "handlingfee" => Strings.HandlingFee,
                        "margin" => Strings.Margin,
                        "tax" => Strings.Tax,
                        "all" => Strings.All,
                        "customaddition" => Strings.CustomAdditions,
                        "fixcost" => Strings.FixedCosts,
                        "material" => Strings.Material,
                        "procedurespecificaddition" => Strings.ProcedureSpecific,
                        "energy" => Strings.Energy,
                        "machine" => Strings.Printer,
                        "workstep" => Strings.Worksteps,
                        "minpowderneeded" => Strings.MinPowderNeeded,
                        "glovecosts" => Strings.GloveCosts,
                        "curingcosts" => Strings.CuringCosts,
                        "washingcosts" => Strings.WashingCosts,
                        "filtercosts" => Strings.FilterCosts,
                        "nozzlewearcosts" => Strings.NozzleWearCosts,
                        "printsheetwearcosts" => Strings.PrintSheetWearCosts,
                        "plaincosts" => Strings.PlainCosts,
                        _ => $"{element.Name} ({GetTranslatetCalculationAttribute(element.AttributeType)})",
                    };
                    translatedCollection.Add(element);
                }
                return translatedCollection;
            }
            catch (Exception)
            {
                return source;
            }
        }

        public static string GetTranslatetCalculationAttribute(CalculationAttributeType type)
        {
            return type switch
            {
                CalculationAttributeType.All => Strings.All,
                CalculationAttributeType.Machine => Strings.Machine,
                CalculationAttributeType.Material => Strings.Material,
                CalculationAttributeType.Energy => Strings.Energy,
                CalculationAttributeType.Workstep => Strings.Workstep,
                CalculationAttributeType.Margin => Strings.Margin,
                CalculationAttributeType.Tax => Strings.Tax,
                CalculationAttributeType.CustomAddition => Strings.CustomAddition,
                CalculationAttributeType.FixCost => Strings.FixCost,
                CalculationAttributeType.ProcedureSpecificAddition => Strings.ProcedureSpecific,
                _ => type.ToString(),
            };
        }
    }
}
