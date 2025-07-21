using PrintCostCalculator3d.Resources.Localization;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace PrintCostCalculator3d.Models.Exporter
{
    public class ExporterTemplate
    {
        #region Properties
        public Guid Id { get; set; }
        public bool IsDefault { get; set; }
        public string Name { get; set; } = string.Empty;
        public ExporterTarget ExporterTarget { get; set; }
        public string TemplatePath { get; set; } = string.Empty;
        public ObservableCollection<ExporterSettings> Settings { get; set; }
        #endregion

        #region Constructor
        public ExporterTemplate()
        {
            Settings = [];
        }
        #endregion

        #region Overrides
        public override string ToString()
        {
            return string.Format("{0}{1}", this.Name, this.IsDefault ? string.Format(" [{0}]", Strings.Default) : string.Empty);
        }
        #endregion
    }
    public class ExporterSettings
    {
        #region Properties
        public Guid Id { get; set; }
        public ExcelCoordinates? Coordinates { get; set; }
        public ExporterAttribute? Attribute { get; set; }
        public string WorkSheetName { get; set; } = string.Empty;
        #endregion

        #region Constructor
        public ExporterSettings() { }
        #endregion

        #region Overrides
        public override string ToString()
        {
            return string.Format("{0} ({1}:{2}@{3})", Attribute?.Property, Coordinates?.Column, Coordinates?.Row, WorkSheetName);
        }
        public override bool Equals(object? obj)
        {
            if (obj is not ExporterSettings item)
                return false;
            return Id.Equals(item.Id);
        }
        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }
        #endregion
    }
    public class ExcelCoordinates
    {
        #region Properties
        public string Column { get; set; } = string.Empty;
        public int Row { get; set; }
        #endregion

        #region Constructor
        public ExcelCoordinates() { }
        #endregion

        #region Overrides
        public override string ToString()
        {
            return string.Format("{0}:{1}", this.Column, this.Row);
        }
        #endregion
    }

    #region Enums
    public enum ExporterTarget
    {
        [LocalizedDescription("Single", typeof(Strings))]
        Single,
        [LocalizedDescription("List", typeof(Strings))]
        List,
        [LocalizedDescription("Common", typeof(Strings))]
        Common,
    }

    public class ExporterAttribute
    {
        #region Properties
        public Guid Id { get; set; }
        public ExporterProperty Property { get; set; }
        public ExporterTarget Target { get; set; }
        #endregion

        #region Constructor
        public ExporterAttribute() { }
        #endregion

        #region Static
        public static List<ExporterAttribute> Attributes =
        [
            
            // Common
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CompanyName},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerAddressCity},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerAddressNumber},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerAddressStreet},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerCountry},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerFirstName},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerId},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.CustomerLastName},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.OfferId},
            new ExporterAttribute() { Target = ExporterTarget.Common, Property = ExporterProperty.UstId},

            // List
            new ExporterAttribute() { Target = ExporterTarget.List, Property = ExporterProperty.CalculationList },
            
            // Single
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationFailrate },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationMargin },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationMaterial },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPriceEnergy },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPriceHandling },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPricePrinter },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPriceMaterial },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPriceTax },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPriceTotal },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPriceWorksteps },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPrinter },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationPrintTime },
            new ExporterAttribute() { Target = ExporterTarget.Single, Property = ExporterProperty.CalculationQuantity },

        ];
        #endregion

        #region Overrides
        public override string ToString()
        {
            return string.Format("{0}", Property);
        }

        public override bool Equals(object? obj)
        {
            if (obj is not ExporterAttribute item)
                return false;
            return Id.Equals(item.Id);
        }
        public override int GetHashCode()
        {
            return Id.GetHashCode();
        }
        #endregion
    }
    public enum ExporterProperty
    {
        [LocalizedDescription("CalculationList", typeof(Strings))]
        CalculationList,
        [LocalizedDescription("CalculationPriceTotal", typeof(Strings))]
        CalculationPriceTotal,
        [LocalizedDescription("CalculationPriceTax", typeof(Strings))]
        CalculationPriceTax,
        [LocalizedDescription("CalculationPriceEnergy", typeof(Strings))]
        CalculationPriceEnergy,
        [LocalizedDescription("CalculationPriceMaterial", typeof(Strings))]
        CalculationPriceMaterial,
        [LocalizedDescription("CalculationPricePrinter", typeof(Strings))]
        CalculationPricePrinter,
        [LocalizedDescription("CalculationPriceWorksteps", typeof(Strings))]
        CalculationPriceWorksteps,
        [LocalizedDescription("CalculationPriceHandling", typeof(Strings))]
        CalculationPriceHandling,
        [LocalizedDescription("CalculationMargin", typeof(Strings))]
        CalculationMargin,
        [LocalizedDescription("CalculationFailrate", typeof(Strings))]
        CalculationFailrate,
        [LocalizedDescription("CalculationQuantity", typeof(Strings))]
        CalculationQuantity,
        [LocalizedDescription("CalculationPrinter", typeof(Strings))]
        CalculationPrinter,
        [LocalizedDescription("CalculationMaterial", typeof(Strings))]
        CalculationMaterial,
        [LocalizedDescription("CalculationPrintTime", typeof(Strings))]
        CalculationPrintTime,

        [LocalizedDescription("CompanyName", typeof(Strings))]
        CompanyName,
        [LocalizedDescription("UstId", typeof(Strings))]
        UstId,
        [LocalizedDescription("CustomerFirstName", typeof(Strings))]
        CustomerFirstName,
        [LocalizedDescription("CustomerLastName", typeof(Strings))]
        CustomerLastName,
        [LocalizedDescription("CustomerId", typeof(Strings))]
        CustomerId,
        [LocalizedDescription("CustomerAddressStreet", typeof(Strings))]
        CustomerAddressStreet,
        [LocalizedDescription("CustomerAddressNumber", typeof(Strings))]
        CustomerAddressNumber,
        [LocalizedDescription("CustomerAddressCity", typeof(Strings))]
        CustomerAddressCity,
        [LocalizedDescription("CustomerCountry", typeof(Strings))]
        CustomerCountry,
        [LocalizedDescription("OfferId", typeof(Strings))]
        OfferId,
        /**/
    }
    #endregion
}
