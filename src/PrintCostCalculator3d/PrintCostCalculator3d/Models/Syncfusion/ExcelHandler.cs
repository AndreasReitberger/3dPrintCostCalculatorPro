using AndreasReitberger.Print3d.SQLite.CustomerAdditions;
using log4net;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Resources.Localization;
using Syncfusion.ExcelToPdfConverter;
using Syncfusion.Pdf;
using Syncfusion.XlsIO;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PrintCostCalculator3d.Models.Syncfusion
{
    public class ExcelHandler
    {
        #region Variables
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Properties

        #endregion

        public static bool ExportCaclulations(
            ObservableCollection<Calculation3d> calcs,
            string path,
            CultureInfo cultureInfo,
            bool asPdf = false
            )
        {
            try
            {
                using ExcelEngine excelEngine = new();
                IApplication application = excelEngine.Excel;

                application.DefaultVersion = ExcelVersion.Excel2013;

                //Create a workbook
                IWorkbook workbook = application.Workbooks.Create(1);
                IWorksheet worksheet = workbook.Worksheets[0];

                worksheet.PageSetup.Orientation = ExcelPageOrientation.Landscape;
                worksheet.UsedRange.AutofitColumns();

                // Create Header
                worksheet.Range["A1"].Text = Strings.Printer;
                //worksheet.Range["A1"].ColumnWidth = 80;
                worksheet.Range["B1"].Text = Strings.Material;
                //worksheet.Range["B1"].ColumnWidth = 80;
                worksheet.Range["C1"].Text = Strings.Name;
                //worksheet.Range["C1"].ColumnWidth = 80;
                worksheet.Range["D1"].Text = $"{Strings.Volume} [cm³]";
                worksheet.Range["E1"].Text = $"{Strings.Weight} [{Strings.Gram}]";
                worksheet.Range["F1"].Text = Strings.Quantity;
                worksheet.Range["G1"].Text = $"{Strings.PrintTime} [h]";
                worksheet.Range["H1"].Text = Strings.PrintCosts;
                worksheet.Range["I1"].Text = Strings.MaterialCosts;
                worksheet.Range["J1"].Text = Strings.EnergyCosts;
                worksheet.Range["K1"].Text = Strings.Worksteps;
                worksheet.Range["L1"].Text = Strings.HandlingFee;
                worksheet.Range["M1"].Text = Strings.Margin;
                worksheet.Range["N1"].Text = Strings.Tax;
                worksheet.Range["O1"].Text = Strings.Total;

                worksheet.Range["A1:O1"].CellStyle.Color = Color.LightGray;
                worksheet.Range["A1:O1"].CellStyle.Font.Color = ExcelKnownColors.White;
                worksheet.Range["A1:O1"].RowHeight = 25;
                worksheet.Range["A1:O1"].CellStyle.Font.Bold = true;

                //string currencySymbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
                string currencySymbol = cultureInfo.NumberFormat.CurrencySymbol;
                //Go to list
                int currentRow = 2;
                for (int i = 0; i < calcs.Count; i++)
                {
                    Calculation3d currentCalculation = calcs[i];
                    if (!currentCalculation.IsCalculated)
                    {
                        // Ensure that the data is refreshed
                        currentCalculation.CalculateCosts();
                    }
                    foreach (Printer3d printer in currentCalculation.Printers)
                    {
                        foreach (Material3d material in currentCalculation.Materials)
                        {
                            // do not export not matching material families
                            if (printer.MaterialType != material.MaterialFamily)
                                continue;
                            //Printer Name
                            worksheet.Range[string.Format("A{0}", currentRow)].Text = printer.Name;
                            //Material name
                            worksheet.Range[string.Format("B{0}", currentRow)].Text = material.Name;
                            //Name
                            worksheet.Range[string.Format("C{0}", currentRow)].Text = currentCalculation.Name;
                            //Volume
                            worksheet.Range[string.Format("D{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.TotalVolume);
                            worksheet.Range[string.Format("D{0}", currentRow)].NumberFormat = "0.00";
                            //Weight
                            var materialUsed = currentCalculation.TotalMaterialUsed;
                            worksheet.Range[string.Format("E{0}", currentRow)].Number = Convert.ToDouble(materialUsed);
                            worksheet.Range[string.Format("E{0}", currentRow)].NumberFormat = "0.00";// + Strings.Gram;
                            //Quantity
                            worksheet.Range[string.Format("F{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.TotalQuantity);
                            worksheet.Range[string.Format("F{0}", currentRow)].NumberFormat = "0";
                            //Print time
                            worksheet.Range[string.Format("G{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.TotalPrintTime);
                            worksheet.Range[string.Format("G{0}", currentRow)].NumberFormat = "0.000";
                            //Print Costs
                            currentCalculation.Material = material;
                            currentCalculation.Printer = printer;
                            // Needed if material or printer is switched
                            currentCalculation.CalculateCosts();

                            var printCosts = currentCalculation.MachineCosts;
                            worksheet.Range[string.Format("H{0}", currentRow)].Number = Convert.ToDouble(printCosts);
                            worksheet.Range[string.Format("H{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            //Material costs
                            var materialCosts = currentCalculation.MaterialCosts;
                            worksheet.Range[string.Format("I{0}", currentRow)].Number = Convert.ToDouble(materialCosts);
                            worksheet.Range[string.Format("I{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            //Energy costs
                            var energyCosts = currentCalculation.EnergyCosts;
                            worksheet.Range[string.Format("J{0}", currentRow)].Number = Convert.ToDouble(energyCosts);
                            worksheet.Range[string.Format("J{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            // Worksteps
                            var workstepCosts = currentCalculation.WorkstepCosts;
                            worksheet.Range[string.Format("K{0}", currentRow)].Number = Convert.ToDouble(workstepCosts);
                            worksheet.Range[string.Format("K{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            // Handling fee
                            worksheet.Range[string.Format("L{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.GetTotalCosts(CalculationAttributeType.FixCost));
                            worksheet.Range[string.Format("L{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            // Margin
                            worksheet.Range[string.Format("M{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.CalculatedMargin);
                            worksheet.Range[string.Format("M{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            //Tax
                            worksheet.Range[string.Format("N{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.CalculatedTax);
                            worksheet.Range[string.Format("N{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";
                            //Total
                            worksheet.Range[string.Format("O{0}", currentRow)].Number = Convert.ToDouble(currentCalculation.TotalCosts);
                            worksheet.Range[string.Format("O{0}", currentRow)].NumberFormat = currencySymbol + "#,##0.00";

                            currentRow++;
                        }
                    }
                }
                if (asPdf)
                {
                    //Open the Excel document to Convert
                    ExcelToPdfConverter converter = new(workbook);
                    ExcelToPdfConverterSettings settings = new();
                    settings.LayoutOptions = LayoutOptions.Automatic;

                    //Initialize PDF document
                    PdfDocument pdfDocument = new();

                    //Convert Excel document into PDF document
                    pdfDocument = converter.Convert(settings);

                    //Save the PDF file
                    pdfDocument.Save(path);
                }
                else
                    workbook.SaveAs(path);

                workbook.Close();
                return true;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return false;
            }
        }

        public static bool ExportCustomers(
            ObservableCollection<Customer3d> customers,
            string path,
            CultureInfo cultureInfo,
            bool asPdf = false)
        {
            try
            {
                using ExcelEngine excelEngine = new();
                IApplication application = excelEngine.Excel;

                application.DefaultVersion = ExcelVersion.Excel2013;

                //Create a workbook
                IWorkbook workbook = application.Workbooks.Create(1);
                IWorksheet worksheet = workbook.Worksheets[0];

                worksheet.PageSetup.Orientation = ExcelPageOrientation.Landscape;
                worksheet.UsedRange.AutofitColumns();

                // Create Header

                worksheet.Range["A1"].Text = Strings.Customer;
                worksheet.Range["A1"].ColumnWidth = 50;
                worksheet.Range["B1"].Text = Strings.Street;
                worksheet.Range["B1"].ColumnWidth = 40;
                worksheet.Range["C1"].Text = Strings.Supplement;
                worksheet.Range["C1"].ColumnWidth = 40;
                worksheet.Range["D1"].Text = Strings.ZipCode;
                worksheet.Range["D1"].ColumnWidth = 20;
                worksheet.Range["E1"].Text = Strings.City;
                worksheet.Range["E1"].ColumnWidth = 20;
                worksheet.Range["F1"].Text = Strings.VATId;
                worksheet.Range["F1"].ColumnWidth = 30;
                worksheet.Range["G1"].Text = Strings.EmailAddress;
                worksheet.Range["G1"].ColumnWidth = 40;
                worksheet.Range["H1"].Text = Strings.PhoneNumber;
                worksheet.Range["H1"].ColumnWidth = 40;

                worksheet.Range["A1:H1"].CellStyle.Color = Color.LightGray;
                worksheet.Range["A1:H1"].CellStyle.Font.Color = ExcelKnownColors.White;
                worksheet.Range["A1:H1"].RowHeight = 25;
                worksheet.Range["A1:H1"].CellStyle.Font.Bold = true;
                //worksheet.Range["A1:H1"].AutofitColumns();

                //string currencySymbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
                string currencySymbol = cultureInfo.NumberFormat.CurrencySymbol;
                //Go to list
                int currentRow = 2;
                for (int i = 0; i < customers.Count; i++)
                {
                    Customer3d currentCustomer = customers[i];
                    bool isCompany = currentCustomer.IsCompany;
                    //Customer Name
                    worksheet.Range[string.Format("A{0}", currentRow)].Text =
                        isCompany ? currentCustomer.Name : $"{currentCustomer.LastName}, {currentCustomer.Name}";

                    Address mainAddress = currentCustomer.Addresses?.FirstOrDefault();
                    if (mainAddress != null)
                    {
                        worksheet.Range[string.Format("B{0}", currentRow)].Text = mainAddress.Street;
                        worksheet.Range[string.Format("C{0}", currentRow)].Text = mainAddress.Supplement;
                        worksheet.Range[string.Format("D{0}", currentRow)].Text = mainAddress.Zip;
                        worksheet.Range[string.Format("E{0}", currentRow)].Text = mainAddress.City;
                    }
                    worksheet.Range[string.Format("F{0}", currentRow)].Text = currentCustomer.VAT;

                    Email emailAddress = currentCustomer.EmailAddresses?.FirstOrDefault();
                    if (emailAddress != null)
                    {
                        worksheet.Range[string.Format("G{0}", currentRow)].Text = emailAddress.EmailAddress;
                    }

                    PhoneNumber phoneNumber = currentCustomer.PhoneNumbers?.FirstOrDefault();
                    if (phoneNumber != null)
                    {
                        worksheet.Range[string.Format("H{0}", currentRow)].Text = phoneNumber.Phone;
                    }
                    currentRow++;
                }

                //worksheet.UsedRange.AutofitColumns();
                if (asPdf)
                {
                    //Open the Excel document to Convert
                    ExcelToPdfConverter converter = new(workbook);
                    ExcelToPdfConverterSettings settings = new();
                    settings.LayoutOptions = LayoutOptions.Automatic;

                    //Initialize PDF document
                    PdfDocument pdfDocument = new();

                    //Convert Excel document into PDF document
                    pdfDocument = converter.Convert(settings);

                    //Save the PDF file
                    pdfDocument.Save(path);
                }
                else
                    workbook.SaveAs(path);

                workbook.Close();
                return true;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return false;
            }
        }

        public static bool WriteCalculationsToTemplate(ObservableCollection<Calculation3d> calcs,
            string template, string path, ExcelWriteTemplateSettings Settings, CultureInfo cultureInfo, bool asPdf = false
            )
        {
            try
            {
                using ExcelEngine excelEngine = new();
                IApplication application = excelEngine.Excel;

                application.DefaultVersion = ExcelVersion.Excel2013;

                //Create a workbook
                IWorkbook workbook = application.Workbooks.Open(template, ExcelOpenType.Automatic);
                IWorksheet worksheet = workbook.Worksheets[0];

                //Accessing first table in the sheet
                IListObject table = worksheet.ListObjects[0];
                //string currencySymbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
                string currencySymbol = cultureInfo.NumberFormat.CurrencySymbol;

                int insertRow = Convert.ToInt32(Settings.StartRow);
                IStyle rowStyle = worksheet.Rows.ElementAt(insertRow).CellStyle;
                worksheet.InsertRow(insertRow, calcs.Count - 1, ExcelInsertOptions.FormatAsAfter);
                //Go to list
                for (int i = 0; i < calcs.Count; i++)
                {
                    int Row = Convert.ToInt32(Settings.StartRow) + i;
                    //worksheet.Rows.ElementAt(Row).CellStyle = rowStyle;

                    string Col = Settings.StartColumn;
                    // Pos
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = i + 1;
                    // Description

                    StringBuilder sb = new();
                    sb.Append(calcs[i].Name);
                    /*
                    sb.AppendLine(string.Format("Volume: {0} | Time: {1}", 
                        Convert.ToDouble(calcs[i].Volume), 
                        Convert.ToDouble(calcs[i].CalculatedPrintTime))
                        );
                        */
                    Col = GetNextColumn(Col, 1);
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].Text = sb.ToString();

                    // Quantity
                    Col = GetNextColumn(Col, 1);
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = Convert.ToDouble(calcs[i].TotalQuantity);
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].NumberFormat = "0";

                    // Single
                    Col = GetNextColumn(Col, 1);
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = (Convert.ToDouble(calcs[i].TotalCosts) / (Convert.ToDouble(calcs[i].TotalQuantity)));
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].NumberFormat = currencySymbol + "#,##0.00";

                    // Total
                    Col = GetNextColumn(Col, 1);
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = Convert.ToDouble(calcs[i].TotalCosts);
                    worksheet.Range[string.Format("{0}{1}", Col, Row)].NumberFormat = currencySymbol + "#,##0.00";

                    if (i < calcs.Count - 1)
                    {
                        var loc = table.Location;
                        //worksheet.InsertRow(Row +1, 1, ExcelInsertOptions.FormatAsBefore);
                    }
                }

                // remove the empty rows
                worksheet.DeleteRow(insertRow + calcs.Count - 1, calcs.Count - 1);
                if (asPdf)
                {
                    //Open the Excel document to Convert
                    ExcelToPdfConverter converter = new(workbook);

                    //Initialize PDF document
                    PdfDocument pdfDocument = new();

                    //Convert Excel document into PDF document
                    pdfDocument = converter.Convert();

                    //Save the PDF file
                    pdfDocument.Save(path);
                }
                else
                    workbook.SaveAs(path);
                return true;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return false;
            }
        }

        public static bool WriteCalculationsToExporterTemplate(ObservableCollection<Calculation3d> calcs,
            string path, ExporterTemplate template, CultureInfo cultureInfo, bool asPdf = false
            )
        {
            try
            {
                using ExcelEngine excelEngine = new();
                IApplication application = excelEngine.Excel;
                bool targetIsFolder = false;
                application.DefaultVersion = ExcelVersion.Excel2013;

                string ext = Path.GetExtension(path);
                targetIsFolder = string.IsNullOrEmpty(ext);

                string root = Path.GetDirectoryName(path);

                string filename = string.Format(@"{0}_{1}{2}",
                    Regex.Replace(Strings.MyCalculation, "[^a-zA-Z0-9_]+", "_", RegexOptions.Compiled),
                    Regex.Replace("1", "[^a-zA-Z0-9_]+", "_", RegexOptions.Compiled),
                    string.IsNullOrEmpty(ext) ? asPdf ? ".pdf" : ".xlsx" : ext
                    );
                filename = GetDuplicatedFileName(targetIsFolder ? path : root, filename);
                //Create a workbook
                IWorkbook workbook = application.Workbooks.Open(template.TemplatePath, ExcelOpenType.Automatic);
                IWorksheet worksheet = workbook.Worksheets[0];

                //string currencySymbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
                string currencySymbol = cultureInfo.NumberFormat.CurrencySymbol;

                foreach (ExporterSettings setting in template.Settings)
                {
                    worksheet = workbook.Worksheets[setting.WorkSheetName];
                    switch (setting.Attribute.Property)
                    {
                        #region List
                        case ExporterProperty.CalculationList:

                            int insertRow = Convert.ToInt32(setting.Coordinates.Row);
                            IStyle rowStyle = worksheet.Rows.ElementAt(insertRow).CellStyle;
                            if (calcs.Count != 1)
                                worksheet.InsertRow(insertRow, calcs.Count - 1, ExcelInsertOptions.FormatAsAfter);
                            //Go to list
                            for (int i = 0; i < calcs.Count; i++)
                            {
                                foreach (Printer3d printer in calcs[i].Printers)
                                {
                                    foreach (Material3d material in calcs[i].Materials)
                                    {
                                        // do not export not matching material families
                                        if (printer.MaterialType != material.MaterialFamily)
                                            continue;

                                        int Row = Convert.ToInt32(insertRow) + i;
                                        string Col = setting.Coordinates.Column;
                                        // Pos
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = i + 1;

                                        calcs[i].Material = material;
                                        calcs[i].Printer = printer;

                                        // Description
                                        StringBuilder sb = new();
                                        sb.Append(calcs[i].Name);

                                        Col = GetNextColumn(Col, 1);
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].Text = sb.ToString();

                                        // Quantity
                                        Col = GetNextColumn(Col, 1);
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = Convert.ToDouble(calcs[i].TotalQuantity);
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].NumberFormat = "0";

                                        // Single
                                        Col = GetNextColumn(Col, 1);
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = (Convert.ToDouble(calcs[i].TotalCosts) / (Convert.ToDouble(calcs[i].TotalQuantity)));
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].NumberFormat = currencySymbol + "#,##0.00";

                                        // Total
                                        Col = GetNextColumn(Col, 1);
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].Number = Convert.ToDouble(calcs[i].TotalCosts);
                                        worksheet.Range[string.Format("{0}{1}", Col, Row)].NumberFormat = currencySymbol + "#,##0.00";

                                        if (i < calcs.Count - 1)
                                        {
                                        }
                                    }
                                }
                            }

                            // remove the empty rows
                            if (calcs.Count != 1)
                                worksheet.DeleteRow(insertRow + calcs.Count, calcs.Count - 1);

                            break;

                            #endregion
                    }
                }

                if (asPdf)
                {
                    //Open the Excel document to Convert
                    ExcelToPdfConverter converter = new(workbook);

                    //Initialize PDF document
                    PdfDocument pdfDocument = new();

                    //Convert Excel document into PDF document
                    pdfDocument = converter.Convert();

                    //Save the PDF file
                    string savePath = targetIsFolder ? Path.Combine(path, filename) : Path.Combine(root, filename);
                    pdfDocument.Save(savePath);
                }
                else
                {
                    string savePath = targetIsFolder ? Path.Combine(path, filename) : Path.Combine(root, filename);
                    workbook.SaveAs(savePath);
                }

                workbook.Close();
                return true;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return false;
            }
        }


        public static bool WriteCalculationToExporterTemplate(Calculation3d calculation,
            string path, ExporterTemplate template, CultureInfo cultureInfo, bool asPdf = false
            )
        {
            try
            {
                using ExcelEngine excelEngine = new();
                IApplication application = excelEngine.Excel;
                bool targetIsFolder = false;
                application.DefaultVersion = ExcelVersion.Excel2013;
                string ext = Path.GetExtension(path);
                targetIsFolder = string.IsNullOrEmpty(ext);

                string root = Path.GetDirectoryName(path);

                // Foreach printer...
                foreach (Printer3d printer in calculation.Printers)
                {
                    //... and material
                    foreach (Material3d material in calculation.Materials)
                    {
                        // do not export not matching material families
                        if (printer.MaterialType != material.MaterialFamily)
                            continue;

                        string filename = string.Format(@"{0}_{1}{2}",
                            Regex.Replace(printer.ToString(), "[^a-zA-Z0-9_]+", "_", RegexOptions.Compiled),
                            Regex.Replace(material.ToString(), "[^a-zA-Z0-9_]+", "_", RegexOptions.Compiled),
                            string.IsNullOrEmpty(ext) ? asPdf ? ".pdf" : ".xlsx" : ext
                            );
                        //Create a workbook
                        IWorkbook workbook = application.Workbooks.Open(template.TemplatePath, ExcelOpenType.Automatic);
                        IWorksheet worksheet = workbook.Worksheets[0];

                        //string currencySymbol = CultureInfo.CurrentCulture.NumberFormat.CurrencySymbol;
                        string currencySymbol = cultureInfo.NumberFormat.CurrencySymbol;

                        foreach (ExporterSettings setting in template.Settings)
                        {
                            worksheet = workbook.Worksheets[setting.WorkSheetName];
                            switch (setting.Attribute.Property)
                            {
                                #region Prices
                                case ExporterProperty.CalculationMargin:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.CalculatedMargin);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPriceMaterial:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.MaterialCosts);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPriceEnergy:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.EnergyCosts);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPriceHandling:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.GetTotalCosts(CalculationAttributeType.FixCost));
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPricePrinter:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.MachineCosts);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPriceTax:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.CalculatedTax);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPriceWorksteps:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.WorkstepCosts);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;

                                case ExporterProperty.CalculationPriceTotal:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.TotalCosts);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = currencySymbol + "#,##0.00";
                                    break;
                                #endregion

                                #region Material
                                case ExporterProperty.CalculationMaterial:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Text
                                        = material.ToString();
                                    break;
                                #endregion

                                #region Printer
                                case ExporterProperty.CalculationPrinter:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Text
                                        = printer.ToString();
                                    break;
                                #endregion

                                #region Misc

                                case ExporterProperty.CalculationFailrate:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.FailRate);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = "#0 %";
                                    break;

                                case ExporterProperty.CalculationPrintTime:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.TotalPrintTime);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = "#0 %";
                                    break;

                                case ExporterProperty.CalculationQuantity:
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].Number
                                        = Convert.ToDouble(calculation.TotalQuantity);
                                    worksheet.Range[string.Format("{0}{1}", setting.Coordinates.Column, setting.Coordinates.Row)].NumberFormat = "0";
                                    break;
                                    #endregion

                            }
                        }

                        if (asPdf)
                        {
                            //Open the Excel document to Convert
                            ExcelToPdfConverter converter = new(workbook);

                            //Initialize PDF document
                            PdfDocument pdfDocument = new();

                            //Convert Excel document into PDF document
                            pdfDocument = converter.Convert();

                            //Save the PDF file
                            string savePath = targetIsFolder ? Path.Combine(path, filename) : Path.Combine(root, filename);
                            pdfDocument.Save(savePath);
                        }
                        else
                        {
                            string savePath = targetIsFolder ? Path.Combine(path, filename) : Path.Combine(root, filename);
                            workbook.SaveAs(savePath);
                        }

                        workbook.Close();
                    }
                }
                return true;
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
                return false;
            }
        }

        public static string GetDuplicatedFileName(string path, string targetFileName)
        {
            string name = string.Empty;
            var parts = targetFileName.Split('_');
            StringBuilder fileName = new();
            for (int i = 0; i < parts.Count() - 1; i++)
            {
                fileName.Append(parts[i]);
            }

            var duplicates = Directory.GetFiles(path).Where(file => file.StartsWith(fileName.ToString()));


            name = string.Format("{0}_{1}{2}", fileName.ToString(), duplicates.Count(), parts[parts.Count() - 1]);

            return name;
        }
        public static List<string> GetWorksheetsFromFile(string path)
        {
            List<string> sheets = new();
            try
            {
                using ExcelEngine excelEngine = new();
                IApplication application = excelEngine.Excel;

                application.DefaultVersion = ExcelVersion.Excel2013;

                //Create a workbook
                IWorkbook workbook = application.Workbooks.Open(path, ExcelOpenType.Automatic);
                sheets = workbook.Worksheets.Select(sheet => sheet.Name).ToList();
            }
            catch (Exception exc)
            {
                logger.Error(string.Format(Strings.EventExceptionOccurredFormated, exc.TargetSite, exc.Message));
            }
            return sheets;
        }

        static string GetNextColumn(string column, int steps = 1)
        {
            StringBuilder sb = new();
            column = column.ToUpper();

            int chars = column.Length;
            for (int i = 0; i < chars; i++)
            {
                if (column[i] == 'Z')
                {
                    sb.Append(string.Format("A{0}", ((char)((int)'A' + (steps - 1))).ToString()));
                }
                else
                    sb.Append(((char)((int)column[i] + steps)));
            }

            return sb.ToString();
        }
    }

    public struct ExcelWriteTemplateSettings
    {
        #region Attributes
        public string StartRow;
        public string StartColumn;
        public int MaxRowsPerPage;
        #endregion
    }
}
