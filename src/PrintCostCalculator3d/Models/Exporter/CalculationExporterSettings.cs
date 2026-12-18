using PrintCostCalculator3d.Enums;
using System;

namespace PrintCostCalculator3d.Models.Exporter
{
    public class CalculationExporterSettings
    {
        #region Properties
        public PdfExportType Type { get; set; } = PdfExportType.Default;
        public bool AddCompanyInfo { get; set; }
        public bool AddLogo { get; set; }
        public bool AddVatId { get; set; }
        public bool AddPhoneNumber { get; set; }
        public bool AddFaxNumber { get; set; }
        public bool AddEmail { get; set; }
        public bool AddWebsite { get; set; }
        public bool AddCustomer { get; set; }
        public bool AddDate { get; set; }
        public bool AddDetailedCostBreakdown { get; set; }
        public bool AddFileList { get; set; }
        public bool AddChart { get; set; }
        public bool AddAttribution { get; set; } = true;
        public bool ShowMarginOnCustomerExports { get; set; } = false;
        public bool AddExtendedCalcReportPage { get; set; } = true;

        #region CompanyInfo
        public string CompanyName { get; set; } = string.Empty;
        public string CompanyAddress { get; set; } = string.Empty;
        public string CompanyZip { get; set; } = string.Empty;
        public string CompanyCity { get; set; } = string.Empty;
        public string CompanyVat { get; set; } = string.Empty;
        public string CompanyPhone { get; set; } = string.Empty;
        public string CompanyFax { get; set; } = string.Empty;
        public string CompanyMail { get; set; } = string.Empty;
        public string CompanyWebsite { get; set; } = string.Empty;
        public byte[] Logo { get; set; } = Array.Empty<byte>();
        public int LogoWidth { get; set; } = 250;
        #endregion

        #region DateTime
        public DateTime Date { get; set; }

        #endregion

        #endregion
    }
}
