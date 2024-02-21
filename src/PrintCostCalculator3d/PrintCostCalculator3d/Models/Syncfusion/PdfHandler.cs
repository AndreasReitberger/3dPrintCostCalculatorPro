using AndreasReitberger.Print3d.Utilities;
using log4net;
using PrintCostCalculator3d.Models.Exporter;
using PrintCostCalculator3d.Resources.Localization;
using PrintCostCalculator3d.Utilities;
using Syncfusion.Pdf;
using Syncfusion.Pdf.Graphics;
using Syncfusion.Pdf.Grid;
using Syncfusion.UI.Xaml.Charts;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Media.Imaging;

namespace PrintCostCalculator3d.Models.Syncfusion
{
    public class PdfHandler
    {
        #region Variables
        static readonly ILog logger = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        #endregion

        #region Methods
        public static void ExportToPdf(Calculation3d calculation, string target, CalculationExporterSettings settings, SfChart? chart, CultureInfo? culture = null) // Stream chartStream = null)
        {
            culture ??= CultureInfo.CurrentCulture;
            PdfDocument document = new();
            PdfPage page = document.Pages.Add();
            PdfGraphics graphics = page.Graphics;
            // Get bounds of the page
            RectangleF bounds = new(PointF.Empty, page.Graphics.ClientSize);

            PdfLayoutFormat layoutFormat = new()
            {
                Layout = PdfLayoutType.Paginate,
                PaginateBounds = bounds
            };

            //Create a new PdfTrueTypeFont instance
            /*
            PdfStandardFont fontUniBody = new(PdfFontFamily.Helvetica, 8);
            PdfStandardFont fontUniBodyUnderlined = new(PdfFontFamily.Helvetica, 8, PdfFontStyle.Underline);
            PdfStandardFont fontUniBodyBold = new(PdfFontFamily.Helvetica, 8, PdfFontStyle.Bold);
            PdfStandardFont fontUniTableContent = new(PdfFontFamily.Helvetica, 8);
            */
            //new PdfTrueTypeFont(new Font("Arial", 14));
            /**/
            string robotoFont = @"\Resources\Fonts\Roboto-Regular.ttf";
            PdfTrueTypeFont fontUniBody = new(new Font(robotoFont, 8), true);
            PdfTrueTypeFont fontUniBodyUnderlined = new(new Font(robotoFont, 8, FontStyle.Underline), true);
            PdfTrueTypeFont fontUniBodyBold = new(new Font(robotoFont, 8, FontStyle.Bold), true);
            PdfTrueTypeFont fontUniTableContent = new(new Font(robotoFont, 8), true);

            PdfFont fontBody = fontUniBody; //new PdfStandardFont(PdfFontFamily.Helvetica, 12);
            PdfFont fontBodyBold = fontUniBodyBold; //new PdfStandardFont(PdfFontFamily.Helvetica, 14, PdfFontStyle.Bold);
            PdfFont fontTableHeader = fontUniBodyBold; //new PdfStandardFont(PdfFontFamily.Helvetica, 12, PdfFontStyle.Bold);
            PdfFont fontTableContent = fontUniTableContent; //new PdfStandardFont(PdfFontFamily.Helvetica, 10);
            //PdfFont fontHeadline = fontUniHeadline; //new PdfStandardFont(PdfFontFamily.Helvetica, 22, PdfFontStyle.Bold);
            PdfFont fontBodyUnderlined = fontUniBodyUnderlined; //new PdfStandardFont(PdfFontFamily.Helvetica, 10, PdfFontStyle.Underline);

            float totalWidth = bounds.Width; // page.Size.Width;
            float totalHeight = bounds.Height; // page.Size.Height;

            float leftMargin = 20;
            float offsetY = 40;
            //float verticalSpacing = 14;

            float currentY = 0;
            //Draw the text
            //graphics.DrawString("Hello World!!!", font, PdfBrushes.Black, new PointF(0, 0));

#if DEBUG
            // Should mark the Center
            //graphics.DrawRectangle(PdfBrushes.LimeGreen, new RectangleF(new PointF(totalWidth / 2 - 1, currentY-4), new SizeF((float)(2), totalHeight)));
            //currentY += 8;
#endif

            // Add Copmany infos
            if (settings.AddCompanyInfo)
            {
                // Add Logo
                if (settings.AddLogo && settings?.Logo?.Length > 0)
                {
                    byte[] resizedImage = ImageResizer.ResizeImage(settings.Logo, settings.LogoWidth);
                    MemoryStream memStream = new(resizedImage);
                    PdfBitmap image = new(memStream);
                    graphics.DrawImage(image, new PointF(0, currentY));
                }
                // Add company infos
                string companyName = settings?.CompanyName;
                if (!string.IsNullOrEmpty(companyName))
                {
                    SizeF companyNameSize = fontBodyBold.MeasureString(companyName);

                    graphics.DrawString(companyName, fontBodyBold, PdfBrushes.Black, new PointF(totalWidth - companyNameSize.Width - leftMargin, currentY));
                    currentY += companyNameSize.Height;
                }

                string companyStreet = settings?.CompanyAddress;
                if (!string.IsNullOrEmpty(companyStreet))
                {
                    SizeF companyStreetSize = fontBody.MeasureString(companyStreet);

                    graphics.DrawString(companyStreet, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyStreetSize.Width - leftMargin, currentY));
                    currentY += companyStreetSize.Height;
                }

                string companyLocation = string.Format("{0} {1}", settings.CompanyZip, settings.CompanyCity);
                if (!string.IsNullOrEmpty(companyLocation))
                {
                    SizeF companyLocationSize = fontBody.MeasureString(companyLocation);

                    graphics.DrawString(companyLocation, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyLocationSize.Width - leftMargin, currentY));
                    currentY += companyLocationSize.Height;
                }
                // Add Vat
                if (settings.AddVatId)
                {
                    string companyVatId = settings.CompanyVat;
                    if (!string.IsNullOrEmpty(companyVatId))
                    {
                        SizeF companyVatIdSize = fontBody.MeasureString(companyVatId);

                        graphics.DrawString(companyVatId, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyVatIdSize.Width - leftMargin, currentY));
                        currentY += companyVatIdSize.Height;
                    }
                }

                // Add phone
                if (settings.AddPhoneNumber)
                {
                    string companyPhone = settings.CompanyPhone;
                    if (!string.IsNullOrEmpty(companyPhone))
                    {
                        SizeF companyPhoneSize = fontBody.MeasureString(companyPhone);

                        graphics.DrawString(companyPhone, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyPhoneSize.Width - leftMargin, currentY));
                        currentY += companyPhoneSize.Height;
                    }
                }
                // Add fax
                if (settings.AddFaxNumber)
                {
                    string companyFax = settings.CompanyFax;
                    if (!string.IsNullOrEmpty(companyFax))
                    {
                        var companyFaxSize = fontBody.MeasureString(companyFax);

                        graphics.DrawString(companyFax, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyFaxSize.Width - leftMargin, currentY));
                        currentY += companyFaxSize.Height;
                    }
                }
                // Add mail
                if (settings.AddEmail)
                {
                    string companyMail = settings.CompanyMail;
                    if (!string.IsNullOrEmpty(companyMail))
                    {
                        var companyMailSize = fontBody.MeasureString(companyMail);

                        graphics.DrawString(companyMail, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyMailSize.Width - leftMargin, currentY));
                        currentY += companyMailSize.Height;
                    }
                }
                // Add website
                if (settings.AddWebsite)
                {
                    string companyWebsite = settings.CompanyWebsite;
                    if (!string.IsNullOrEmpty(companyWebsite))
                    {
                        var companyWebsiteSize = fontBody.MeasureString(companyWebsite);

                        graphics.DrawString(companyWebsite, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyWebsiteSize.Width - leftMargin, currentY));
                        currentY += companyWebsiteSize.Height;
                    }
                }

            }

            // Customer
            if (settings.AddCustomer)
            {
                if (calculation.Customer != null)
                {

                    if (settings.AddCompanyInfo)
                    {

                        string companyInfoString = string.Format("{0}, {1}, {2} {3}", settings.CompanyName, settings.CompanyAddress, settings.CompanyZip, settings.CompanyCity);
                        var companyInfoStringSize = fontBodyUnderlined.MeasureString(companyInfoString);

                        graphics.DrawString(companyInfoString, fontBodyUnderlined, PdfBrushes.Black, 0, currentY += offsetY);
                        currentY += companyInfoStringSize.Height;
                    }

                    SizeF customerNameSize = fontBodyBold.MeasureString(calculation.Customer.FullName);
                    graphics.DrawString(string.Format("{0}{1}", "", calculation.Customer.FullName), fontBodyBold, PdfBrushes.Black, 0, currentY); // += offsetY / 4);
                    currentY += customerNameSize.Height;

                    if (calculation.Customer.Addresses.Count > 0)
                    {
                        customerNameSize = fontBody.MeasureString(calculation.Customer.FullName);
                        var address = calculation.Customer.Addresses[0];
                        graphics.DrawString(address.Street ?? string.Empty, fontBody, PdfBrushes.Black, 0, currentY);
                        currentY += customerNameSize.Height;

                        graphics.DrawString(string.Format("{0} {1}", address.Zip ?? string.Empty, address.City ?? string.Empty), fontBody, PdfBrushes.Black, 0, currentY);
                        currentY += customerNameSize.Height;

                        graphics.DrawString(address.CountryCode ?? string.Empty, fontBody, PdfBrushes.Black, 0, currentY);
                        currentY += customerNameSize.Height;
                    }
                }
            }

            // Offer info
            string offer = Strings.CalculationReport;
            SizeF offerSize = fontBodyBold.MeasureString(offer);

            graphics.DrawRectangle(PdfBrushes.LightGray, new RectangleF(new PointF(0, currentY += 40), new SizeF((float)(page.Size.Width - 2 * leftMargin), 40)));
            graphics.DrawString(offer, fontBodyBold, PdfBrushes.Black, new RectangleF((float)(10), currentY + (40 - offerSize.Height) / 2, (float)(page.Size.Width - 2 * leftMargin), 40), new PdfStringFormat()
            {
                Alignment = PdfTextAlignment.Justify,
                TextDirection = PdfTextDirection.LeftToRight,
            });

            // Date
            if (settings.AddDate)
            {
                string dateString = settings.Date.ToShortDateString();
                SizeF dateStringSize = fontBodyBold.MeasureString(dateString);
                graphics.DrawString(dateString, fontBodyBold, PdfBrushes.Black, new RectangleF((float)(totalWidth - leftMargin - dateStringSize.Width), currentY + (40 - dateStringSize.Height) / 2, dateStringSize.Width, 40), new PdfStringFormat()
                {
                    Alignment = PdfTextAlignment.Left,
                });

            }

            currentY += 24;

            PdfGridStyle gridStyle = new()
            {
                BorderOverlapStyle = PdfBorderOverlapStyle.Overlap,
                CellPadding = new PdfPaddings(),
                CellSpacing = 0,
                Font = fontTableContent
            };
            PdfGridRowStyle headerStyle = new()
            {
                BackgroundBrush = PdfBrushes.DarkGray,
                TextBrush = PdfBrushes.White,
                Font = fontTableHeader
            };
            PdfGridRowStyle rowStyle = new()
            {
                BackgroundBrush = PdfBrushes.White, //new PdfBrush( (Color)retVal;
                TextBrush = PdfBrushes.Black,
                Font = fontTableContent
            };
            PdfGridRowStyle rowStyleAlternate = new()
            {
                BackgroundBrush = PdfBrushes.LightGray,
                TextBrush = PdfBrushes.Black,
                Font = fontTableContent
            };

            // Total table 
            if (true)
            {
                string overview = Strings.Overview;
                SizeF overviewStringSize = fontBodyBold.MeasureString(overview);

                //graphics.DrawString(details, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - detailsStringSize.Width) / 2) - leftMargin,
                graphics.DrawString(overview, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - overviewStringSize.Width) / 2), // - leftMargin,
                    currentY += (24 + overviewStringSize.Height), overviewStringSize.Width, overviewStringSize.Height), new PdfStringFormat()
                    {
                        Alignment = PdfTextAlignment.Justify,
                    });

                // Total Table
                PdfGrid pdfGrid = new()
                {
                    Style = gridStyle
                };
                pdfGrid.Columns.Add(4);

                _ = pdfGrid.Headers.Add(1);
                PdfGridRow pdfGridHeader = pdfGrid.Headers[0];
                pdfGridHeader.Height = 24;

                pdfGridHeader.Cells[0].Value = Strings.Name;
                pdfGridHeader.Cells[1].Value = Strings.Quantity;
                pdfGridHeader.Cells[2].Value = Strings.PrintTime;
                pdfGridHeader.Cells[3].Value = Strings.Total;

                foreach (PdfGridCell cell in pdfGridHeader.Cells)
                {
                    cell.StringFormat.Alignment = PdfTextAlignment.Center;
                    cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                    cell.Style.Borders.All = PdfPens.Transparent;
                }

                pdfGridHeader.Style = headerStyle;

                PdfGridRow pdfGridRow = pdfGrid.Rows.Add();
                pdfGridRow.Style = rowStyle;
                pdfGridRow.Height = 20;

                TimeSpan totalPrintTime = TimeSpan.FromHours(calculation.TotalPrintTime);
                pdfGridRow.Cells[0].Value = calculation.Name;
                pdfGridRow.Cells[1].Value = calculation.TotalQuantity.ToString();
                pdfGridRow.Cells[2].Value = new TimeSpan(totalPrintTime.Days, totalPrintTime.Hours, totalPrintTime.Minutes, totalPrintTime.Seconds).ToString();
                //pdfGridRow.Cells[2].Value = string.Format("{0:N2} h", calculation.TotalPrintTime);
                pdfGridRow.Cells[3].Value = calculation.TotalCosts.ToString("C", culture); // string.Format("C", calculation.TotalCosts);

                foreach (PdfGridRow row in pdfGrid.Rows)
                {
                    foreach (PdfGridCell cell in row.Cells)
                    {
                        cell.StringFormat.Alignment = PdfTextAlignment.Center;
                        cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                        cell.Style.Borders.All = PdfPens.Transparent;
                    }
                }
                //_ = pdfGrid.Draw(page, new PointF(0, currentY += 64));
                _ = pdfGrid.Draw(page, new PointF(0, currentY += 32));
                currentY += 24;
            }

            // Diagram
            /* */
            if (settings.AddChart && chart != null)
            {
                string chartString = Strings.Chart;
                SizeF chartStringSize = fontBodyBold.MeasureString(chartString);

                //graphics.DrawString(details, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - detailsStringSize.Width) / 2) - leftMargin,
                graphics.DrawString(chartString, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - chartStringSize.Width) / 2), // - leftMargin,
                    currentY += 24 + chartStringSize.Height, chartStringSize.Width, chartStringSize.Height), new PdfStringFormat()
                    {
                        Alignment = PdfTextAlignment.Justify,
                    });

                float chartHeight = 150;
                float chartWidth = 150 / (float)chart.ActualHeight * (float)chart.ActualWidth;
                if (chartWidth == float.NaN)
                {
                    chartWidth = 180;
                }

                using (Stream chartStream = new MemoryStream())
                {
                    chart.Save(chartStream, new PngBitmapEncoder());
                    graphics.DrawImage(PdfImage.FromStream(chartStream), (totalWidth - chartWidth) / 2 /* - leftMargin *2*/, currentY += 16, // += 32,
                        chartWidth, chartHeight);
                }
                currentY += chartHeight;
            }
            else
            {
                currentY += 36;
            }

            // Detail table 
            if (settings.Type == Enums.PdfExportType.Default)
            {
                if (settings.AddDetailedCostBreakdown)
                {
                    string details = Strings.Details;
                    SizeF detailsStringSize = fontBodyBold.MeasureString(details);
                    // Create table
                    PdfGrid pdfGridDetails = new()
                    {
                        Style = gridStyle
                    };
                    // Prepare header
                    pdfGridDetails.Columns.Add(2);
                    _ = pdfGridDetails.Headers.Add(1);
                    PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                    pdfGridHeader.Height = 24;

                    pdfGridHeader.Cells[0].Value = Strings.Part;
                    pdfGridHeader.Cells[1].Value = Strings.Costs;

                    foreach (PdfGridCell cell in pdfGridHeader.Cells)
                    {
                        cell.StringFormat.Alignment = PdfTextAlignment.Center;
                        cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                        cell.Style.Borders.All = PdfPens.Transparent;
                    }
                    pdfGridHeader.Style = headerStyle;

                    // Fill table
                    List<Calculation3dChartItem> costs = ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetCosts(calculation))?.ToList();
                    costs.AddRange(ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetMachineCosts(calculation)));
                    costs.AddRange(ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetMaterialCosts(calculation)));

                    List<IGrouping<CalculationAttributeType, Calculation3dChartItem>> additionalCosts = costs
                            //.Where(f => f?.FileId == file?.Id)
                            .GroupBy(cost => cost.AttributeType)
                            .ToList();
                    int i = 0;
                    foreach (IGrouping<CalculationAttributeType, Calculation3dChartItem> item in additionalCosts)
                    {
                        var curItem = item.FirstOrDefault();
                        string name = curItem?.Name;//?.Replace($"({file.Name})", string.Empty);
                        double value = item.Sum(item => item.Value);
                        File3d file = calculation.Files?.FirstOrDefault(f => f?.Id == curItem?.FileId);
                        if (file != null)
                        {
                            // Remove the file name from the attribute
                            name = name?.Replace($"({file.Name})", string.Empty);
                        }

                        if (curItem?.AttributeType == CalculationAttributeType.Workstep || curItem?.AttributeType == CalculationAttributeType.ProcedureSpecificAddition)
                        {
                            // Combine worsteps of same name
                            List<IGrouping<string, Calculation3dChartItem>> combinedItems = item.GroupBy(ws => ws.Name).ToList();
                            // For worksteps, don't sum the costs, print it individually.
                            foreach (IGrouping<string, Calculation3dChartItem> items in combinedItems)
                            {
                                Calculation3dChartItem primaryItem = items.First();
                                int alternate = i % 2;
                                name = primaryItem.Name;
                                value = items.Sum(ws => ws.Value);

                                PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                                pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                                pdfGridRow.Height = 20;

                                pdfGridRow.Cells[0].Value = name;
                                pdfGridRow.Cells[1].Value = value.ToString("C", culture); // string.Format("C", value);
                                i++;
                            }
                        }
                        else
                        {
                            int alternate = i % 2;
                            PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                            pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                            pdfGridRow.Height = 20;

                            pdfGridRow.Cells[0].Value = name;
                            pdfGridRow.Cells[1].Value = value.ToString("C", culture); // string.Format("C", value);
                            i++;
                        }
                    }

                    foreach (PdfGridRow row in pdfGridDetails.Rows)
                    {
                        foreach (PdfGridCell cell in row.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                    }
                    float gridHeight = CalculateGridHeight(pdfGridDetails);
                    // Detect page overlap
                    if (currentY + gridHeight + detailsStringSize.Height + 24 > bounds.Height)
                    {
                        page = document.Pages.Add();
                        graphics = page.Graphics;
                        currentY = 0;
                    }
                    // Draw headline after size check, otherwise the headline can land on the previous page
                    graphics.DrawString(details, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - detailsStringSize.Width) / 2), // - leftMargin,
                        currentY += 24 + detailsStringSize.Height, detailsStringSize.Width, detailsStringSize.Height), new PdfStringFormat()
                        {
                            Alignment = PdfTextAlignment.Justify,
                        });
                    _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                    currentY += gridHeight;
                }
            }
            else
            {
                if (settings.AddDetailedCostBreakdown)
                {
                    string details = Strings.Details;
                    SizeF detailsStringSize = fontBodyBold.MeasureString(details);

                    // Create table
                    PdfGrid pdfGridDetails = new()
                    {
                        Style = gridStyle
                    };
                    // Prepare header
                    pdfGridDetails.Columns.Add(2);
                    _ = pdfGridDetails.Headers.Add(1);
                    PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                    pdfGridHeader.Height = 24;

                    pdfGridHeader.Cells[0].Value = Strings.FileName;
                    pdfGridHeader.Cells[1].Value = Strings.Costs;
                    //pdfGridHeader.Cells[2].Value = Strings.Margin;

                    foreach (PdfGridCell cell in pdfGridHeader.Cells)
                    {
                        cell.StringFormat.Alignment = PdfTextAlignment.Center;
                        cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                        cell.Style.Borders.All = PdfPens.Transparent;
                    }
                    pdfGridHeader.Style = headerStyle;

                    // Fill table
                    List<Calculation3dChartItem> costs = ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetCosts(calculation))?.ToList();
                    costs.AddRange(ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetMachineCosts(calculation)));
                    costs.AddRange(ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetMaterialCosts(calculation)));

                    // Unlinked costs
                    List<Calculation3dChartItem> commonCosts = costs.Where(c => c.FileId == Guid.Empty).ToList();
                    int totalFilesCount = calculation.Files.Select(file => file.Quantity)?.Sum() ?? 1;
                    int i = 0;
                    int alternate = i;
                    PdfGridRow pdfGridRow;
                    foreach (File3d file in calculation.Files)
                    {
                        alternate = i % 2;
                        pdfGridRow = pdfGridDetails.Rows.Add();
                        pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                        pdfGridRow.Height = 20;
                        pdfGridRow.Cells[0].Value = $"{file.Name} ({file.Quantity}x)";

                        List<Calculation3dChartItem> printCosts = costs.Where(c => c.FileId == file.Id).ToList();
                        double fileCosts =
                            (printCosts?.Sum(printCost => printCost.Value) ?? 0) +
                            (((commonCosts?.Sum(commonCosts => commonCosts.Value) / totalFilesCount) ?? 0) * file.Quantity);
                        pdfGridRow.Cells[1].Value = fileCosts.ToString("C3", culture); // string.Format("C", fileCosts);
                        i++;
                    }
                    foreach (PdfGridRow row in pdfGridDetails.Rows)
                    {
                        foreach (PdfGridCell cell in row.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                    }

                    float gridHeight = CalculateGridHeight(pdfGridDetails);
                    // Detect page overlap
                    if (currentY + gridHeight + detailsStringSize.Height + 24 > bounds.Height)
                    {
                        page = document.Pages.Add();
                        graphics = page.Graphics;
                        currentY = 0;
                    }
                    // Draw headline after size check, otherwise the headline can land on the previous page
                    graphics.DrawString(details, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - detailsStringSize.Width) / 2), // - leftMargin,
                        currentY += 24 + detailsStringSize.Height, detailsStringSize.Width, detailsStringSize.Height), new PdfStringFormat()
                        {
                            Alignment = PdfTextAlignment.Center,
                        });
                    _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                    currentY += gridHeight;
                }
                if (settings.AddDetailedCostBreakdown)
                {
                    string additions = Strings.Additons;
                    SizeF additionsStringSize = fontBodyBold.MeasureString(additions);
                    int j = 0;
                    // Fill table
                    List<Calculation3dChartItem> costs = ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetCosts(calculation))?.ToList();
                    costs.AddRange(ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetMachineCosts(calculation)));
                    costs.AddRange(ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetMaterialCosts(calculation)));

                    foreach (File3d file in calculation.Files)
                    {
                        double margin = 0;
                        string additionFileName = file.Name;
                        SizeF additionFileNameStringSize = fontBodyBold.MeasureString(additionFileName);

                        // Create table
                        PdfGrid pdfGridDetails = new()
                        {
                            Style = gridStyle
                        };
                        // Prepare header
                        pdfGridDetails.Columns.Add(2);
                        _ = pdfGridDetails.Headers.Add(1);
                        PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                        pdfGridHeader.Height = 24;

                        pdfGridHeader.Cells[0].Value = Strings.Additional;
                        pdfGridHeader.Cells[1].Value = Strings.Costs;
                        //pdfGridHeader.Cells[2].Value = Strings.Margin;

                        foreach (PdfGridCell cell in pdfGridHeader.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                        pdfGridHeader.Style = headerStyle;

                        List<IGrouping<CalculationAttributeType, Calculation3dChartItem>> additionalCosts = costs
                            .Where(f => f?.FileId == file?.Id)
                            .GroupBy(cost => cost.AttributeType)
                            .ToList();
                        int i = 0;
                        if (settings?.ShowMarginOnCustomerExports == false)
                        {
                            int count = costs.Where(f => f?.FileId == file?.Id && f?.AttributeType != CalculationAttributeType.FixCost).Count();
                            margin = (additionalCosts?
                                .Where(item => item.Key == CalculationAttributeType.Margin)?
                                .Sum(cost => cost.Sum(costItem => costItem.Value)) ?? 0) / count;
                        }
                        foreach (IGrouping<CalculationAttributeType, Calculation3dChartItem> item in additionalCosts)
                        {
                            Calculation3dChartItem? curItem = item.FirstOrDefault();
                            //string name = curItem?.Name;//?.Replace($"({file.Name})", string.Empty);
                            string name = curItem?.Name?.Replace($"({file.Name})", string.Empty);
                            double value = item.Sum(item => item.Value);

                            if (settings?.ShowMarginOnCustomerExports == false)
                            {
                                if (curItem?.AttributeType == CalculationAttributeType.Margin)
                                {
                                    // Skip the margin as single position
                                    continue;
                                }
                                // Don't apply the margin on a fix cost item
                                else if (curItem?.AttributeType != CalculationAttributeType.FixCost)
                                {
                                    // Add the margin
                                    value += margin;
                                }
                            }

                            if (curItem?.AttributeType == CalculationAttributeType.Workstep || curItem?.AttributeType == CalculationAttributeType.ProcedureSpecificAddition)
                            {
                                // Combine worsteps of same name
                                List<IGrouping<string, Calculation3dChartItem>> combinedItems = item.GroupBy(ws => ws.Name).ToList();
                                // For worksteps, don't sum the costs, print it individually.
                                foreach (IGrouping<string, Calculation3dChartItem> items in combinedItems)
                                {
                                    Calculation3dChartItem primaryItem = items.First();
                                    int alternate = i % 2;
                                    name = primaryItem.Name;
                                    value = items.Sum(ws => ws.Value);

                                    PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                                    pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                                    pdfGridRow.Height = 20;

                                    pdfGridRow.Cells[0].Value = name;
                                    pdfGridRow.Cells[1].Value = value.ToString("C", culture); // string.Format("C", value);
                                    i++;
                                }
                            }
                            else
                            {
                                int alternate = i % 2;
                                PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                                pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                                pdfGridRow.Height = 20;

                                pdfGridRow.Cells[0].Value = name;
                                pdfGridRow.Cells[1].Value = value.ToString("C", culture);
                                i++;
                            }
                        }

                        foreach (PdfGridRow row in pdfGridDetails.Rows)
                        {
                            foreach (PdfGridCell cell in row.Cells)
                            {
                                cell.StringFormat.Alignment = PdfTextAlignment.Center;
                                cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                                cell.Style.Borders.All = PdfPens.Transparent;
                            }
                        }
                        float gridHeight = CalculateGridHeight(pdfGridDetails);
                        // Detect page overlap
                        if (currentY + gridHeight + additionsStringSize.Height + (j == 0 ? additionFileNameStringSize.Height + 24 : 0) + 24 * 2 > bounds.Height) // * document.Pages.Count)
                        {
                            page = document.Pages.Add();
                            graphics = page.Graphics;
                            currentY = 0;
                        }

                        if (j == 0)
                        {
                            // Draw the overall headline after size check, otherwise the headline can land on the previous page
                            graphics.DrawString(additions, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - additionsStringSize.Width) / 2), // - leftMargin,
                            currentY += 24 + additionsStringSize.Height, additionsStringSize.Width, additionsStringSize.Height), new PdfStringFormat()
                            {
                                Alignment = PdfTextAlignment.Center,
                            });
                        }

                        // Draw headline after size check, otherwise the headline can land on the previous page
                        graphics.DrawString(additionFileName, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - additionFileNameStringSize.Width) / 2), // - leftMargin,
                            currentY += 24 + additionFileNameStringSize.Height, additionFileNameStringSize.Width, additionFileNameStringSize.Height), new PdfStringFormat()
                            {
                                Alignment = PdfTextAlignment.Center,
                            });
                        _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                        currentY += gridHeight;
                        j++;
                    }

                    // Unlinked, common costs
                    List<IGrouping<string, Calculation3dChartItem>> commonCosts = costs
                        .Where(f => f?.FileId == Guid.Empty &&
                        f.AttributeType != CalculationAttributeType.Margin &&
                        f.AttributeType != CalculationAttributeType.Workstep)
                        .GroupBy(ws => ws.Name)
                        .ToList();
                    if (commonCosts?.Count > 0)
                    {
                        string common = Strings.CommonCosts;
                        SizeF commonStringSize = fontBodyBold.MeasureString(common);

                        // Create table
                        PdfGrid pdfGridDetails = new()
                        {
                            Style = gridStyle
                        };
                        // Prepare header
                        pdfGridDetails.Columns.Add(2);
                        _ = pdfGridDetails.Headers.Add(1);
                        PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                        pdfGridHeader.Height = 24;

                        pdfGridHeader.Cells[0].Value = Strings.Additional;
                        pdfGridHeader.Cells[1].Value = Strings.Costs;
                        //pdfGridHeader.Cells[2].Value = Strings.Margin;
                        foreach (PdfGridCell cell in pdfGridHeader.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                        pdfGridHeader.Style = headerStyle;

                        int i = 0;
                        j = 0;
                        foreach (IGrouping<string, Calculation3dChartItem> cost in commonCosts)
                        {
                            Calculation3dChartItem? curItem = cost.FirstOrDefault();
                            //string name = curItem?.Name;//?.Replace($"({file.Name})", string.Empty);
                            string name = curItem?.Name ?? string.Empty;
                            double value = cost.Sum(item => item.Value);

                            // Combine worsteps of same name
                            List<IGrouping<string, Calculation3dChartItem>> combinedCosts = cost.GroupBy(ws => ws.Name).ToList();
                            // For worksteps, don't sum the costs, print it individually.
                            foreach (IGrouping<string, Calculation3dChartItem> workstepsGroup in combinedCosts)
                            {
                                Calculation3dChartItem workstepItem = workstepsGroup.First();
                                int alternate = i % 2;
                                name = workstepItem.Name;
                                value = workstepsGroup.Sum(ws => ws.Value);

                                PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                                pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                                pdfGridRow.Height = 20;

                                pdfGridRow.Cells[0].Value = name;
                                pdfGridRow.Cells[1].Value = value.ToString("C", culture);
                                i++;
                            }
                        }

                        foreach (PdfGridRow row in pdfGridDetails.Rows)
                        {
                            foreach (PdfGridCell cell in row.Cells)
                            {
                                cell.StringFormat.Alignment = PdfTextAlignment.Center;
                                cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                                cell.Style.Borders.All = PdfPens.Transparent;
                            }
                        }
                        float gridHeight = CalculateGridHeight(pdfGridDetails);
                        // Detect page overlap
                        if (currentY + gridHeight + additionsStringSize.Height + (j == 0 ? commonStringSize.Height + 24 : 0) + 24 * 2 > bounds.Height) // * document.Pages.Count)
                        {
                            page = document.Pages.Add();
                            graphics = page.Graphics;
                            currentY = 0;
                        }

                        if (j == 0)
                        {
                            // Draw the overall headline after size check, otherwise the headline can land on the previous page
                            graphics.DrawString(common, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - commonStringSize.Width) / 2), // - leftMargin,
                            currentY += 24 + commonStringSize.Height, commonStringSize.Width, commonStringSize.Height), new PdfStringFormat()
                            {
                                Alignment = PdfTextAlignment.Center,
                            });
                        }
                        _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                        currentY += gridHeight;
                    }

                    // Worksteps
                    List<IGrouping<string, Calculation3dChartItem>> workstepCosts = costs
                        .Where(f => f?.FileId == Guid.Empty && f?.AttributeType == CalculationAttributeType.Workstep)
                        //.GroupBy(cost => cost.AttributeType)
                        .GroupBy(ws => ws.Name)
                        .ToList();
                    if (workstepCosts?.Count > 0)
                    {
                        string worksteps = Strings.Worksteps;
                        SizeF workstepsStringSize = fontBodyBold.MeasureString(worksteps);

                        // Create table
                        PdfGrid pdfGridDetails = new()
                        {
                            Style = gridStyle
                        };
                        // Prepare header
                        pdfGridDetails.Columns.Add(2);
                        _ = pdfGridDetails.Headers.Add(1);
                        PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                        pdfGridHeader.Height = 24;

                        pdfGridHeader.Cells[0].Value = Strings.Workstep;
                        pdfGridHeader.Cells[1].Value = Strings.Costs;
                        //pdfGridHeader.Cells[2].Value = Strings.Margin;
                        foreach (PdfGridCell cell in pdfGridHeader.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                        pdfGridHeader.Style = headerStyle;

                        int i = 0;
                        j = 0;
                        foreach (IGrouping<string, Calculation3dChartItem> workstep in workstepCosts)
                        {
                            Calculation3dChartItem? curItem = workstep.FirstOrDefault();
                            //string name = curItem?.Name;//?.Replace($"({file.Name})", string.Empty);
                            string name = curItem?.Name ?? string.Empty;
                            double value = workstep.Sum(item => item.Value);

                            if (curItem?.AttributeType == CalculationAttributeType.Workstep)
                            {
                                // Combine worsteps of same name
                                List<IGrouping<string, Calculation3dChartItem>> combinedWorksteps = workstep.GroupBy(ws => ws.Name).ToList();
                                // For worksteps, don't sum the costs, print it individually.
                                foreach (IGrouping<string, Calculation3dChartItem> workstepsGroup in combinedWorksteps)
                                {
                                    Calculation3dChartItem workstepItem = workstepsGroup.First();
                                    int alternate = i % 2;
                                    name = workstepItem.Name;
                                    value = workstepsGroup.Sum(ws => ws.Value);

                                    PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                                    pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                                    pdfGridRow.Height = 20;

                                    pdfGridRow.Cells[0].Value = name;
                                    pdfGridRow.Cells[1].Value = value.ToString("C", culture);
                                    i++;
                                }
                            }
                            else
                            {
                                int alternate = i % 2;
                                PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                                pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                                pdfGridRow.Height = 20;

                                pdfGridRow.Cells[0].Value = name;
                                pdfGridRow.Cells[1].Value = value.ToString("C", culture);
                                i++;
                            }
                        }

                        foreach (PdfGridRow row in pdfGridDetails.Rows)
                        {
                            foreach (PdfGridCell cell in row.Cells)
                            {
                                cell.StringFormat.Alignment = PdfTextAlignment.Center;
                                cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                                cell.Style.Borders.All = PdfPens.Transparent;
                            }
                        }
                        float gridHeight = CalculateGridHeight(pdfGridDetails);
                        // Detect page overlap
                        if (currentY + gridHeight + additionsStringSize.Height + (j == 0 ? workstepsStringSize.Height + 24 : 0) + 24 * 2 > bounds.Height) // * document.Pages.Count)
                        {
                            page = document.Pages.Add();
                            graphics = page.Graphics;
                            currentY = 0;
                        }

                        if (j == 0)
                        {
                            // Draw the overall headline after size check, otherwise the headline can land on the previous page
                            graphics.DrawString(worksteps, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - workstepsStringSize.Width) / 2), // - leftMargin,
                            currentY += 24 + workstepsStringSize.Height, workstepsStringSize.Width, workstepsStringSize.Height), new PdfStringFormat()
                            {
                                Alignment = PdfTextAlignment.Center,
                            });
                        }
                        _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                        currentY += gridHeight;
                    }
                    //currentY += 24;
                }
            }

            // File information
            if (settings.AddFileList)
            {
                string files = Strings.Files;
                SizeF filesStringSize = fontBodyBold.MeasureString(files);

                //graphics.DrawString(files, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - filesStringSize.Width) / 2) - leftMargin,
                /*
                graphics.DrawString(files, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - filesStringSize.Width) / 2), // - leftMargin,
                    currentY += 24 + filesStringSize.Height, filesStringSize.Width, filesStringSize.Height), new PdfStringFormat()
                    {
                        Alignment = PdfTextAlignment.Center,
                    });
                */
                // Crate table
                PdfGrid pdfGridFiles = new()
                {
                    Style = gridStyle
                };
                // Prepare header
                pdfGridFiles.Columns.Add(5);
                _ = pdfGridFiles.Headers.Add(1);
                PdfGridRow pdfGridHeader = pdfGridFiles.Headers[0];
                pdfGridHeader.Height = 24;

                pdfGridHeader.Cells[0].Value = Strings.FileName;
                pdfGridHeader.Cells[1].Value = Strings.Volume;
                pdfGridHeader.Cells[2].Value = Strings.PrintTime;
                pdfGridHeader.Cells[3].Value = Strings.Failrate;
                pdfGridHeader.Cells[4].Value = Strings.Quantity;

                foreach (PdfGridCell cell in pdfGridHeader.Cells)
                {
                    cell.StringFormat.Alignment = PdfTextAlignment.Center;
                    cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                    cell.Style.Borders.All = PdfPens.Transparent;
                }
                pdfGridHeader.Style = headerStyle;

                // Fill table
                int i = 0;
                foreach (File3d item in calculation.Files)
                {
                    IEnumerable<CalculationAttribute>? printTimes = calculation?.PrintTimes?.Where(f => f?.FileId == item?.Id);
                    CalculationAttribute? calculatedFailTime = printTimes?.FirstOrDefault(f => f.Item == CalculationAttributeItem.FailRate);
                    TimeSpan failTime = TimeSpan.FromHours(calculatedFailTime is null ? 0 : calculatedFailTime.Value);

                    int alternate = i % 2;
                    PdfGridRow pdfGridRow = pdfGridFiles.Rows.Add();
                    pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                    pdfGridRow.Height = 20;
                    // If a weight is specified, use it to calculate the volume out of it.
                    if (item?.Volume <= 0 && item?.Weight?.Weight > 0)
                    {
                        item.Volume = (item?.Weight?.WeightInGramm / (calculation?.Material?.Density ?? 1)) ?? 0;
                    }
                    pdfGridRow.Cells[0].Value = item.Name;
                    pdfGridRow.Cells[1].Value = string.Format("{0:N2} cm³", item.Volume);
                    /*
                    pdfGridRow.Cells[2].Value = calculatedFailTime is null ?
                        TimeSpan.FromHours(item.PrintTime).ToString() : $"{TimeSpan.FromHours(item.PrintTime)} (+ {TimeSpan.FromHours(calculatedFailTime.Value)})";
                    */
                    pdfGridRow.Cells[2].Value = TimeSpan.FromHours(item.PrintTime).ToString();
                    pdfGridRow.Cells[3].Value = $"+ {new TimeSpan(failTime.Days, failTime.Hours, failTime.Minutes, failTime.Seconds)}";
                    pdfGridRow.Cells[4].Value = item.Quantity.ToString();
                    i++;
                }

                foreach (PdfGridRow row in pdfGridFiles.Rows)
                {
                    foreach (PdfGridCell cell in row.Cells)
                    {
                        cell.StringFormat.Alignment = PdfTextAlignment.Center;
                        cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                        cell.Style.Borders.All = PdfPens.Transparent;
                    }
                }
                float gridHeight = CalculateGridHeight(pdfGridFiles);
                // Detect page overlap
                if (currentY + gridHeight + filesStringSize.Height + 24 > bounds.Height) // * document.Pages.Count)
                {
                    page = document.Pages.Add();
                    graphics = page.Graphics;
                    currentY = 0;
                }
                // Draw headline after size check, otherwise the headline can land on the previous page
                graphics.DrawString(files, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - filesStringSize.Width) / 2), // - leftMargin,
                    currentY += 24 + filesStringSize.Height, filesStringSize.Width, filesStringSize.Height), new PdfStringFormat()
                    {
                        Alignment = PdfTextAlignment.Center,
                    });
                _ = pdfGridFiles.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                currentY += gridHeight;
            }

            /*
            if (document.Pages.Count > 1)
            {
                graphics = document.Pages[document.Pages.Count - 1].Graphics;
                currentY -= bounds.Height;
                //currentY = currentY - bounds.Height;
            }
            */
            // Watermark
            //if (currentY < totalHeight - 92 && settings.AddAttribution)
            if (settings.AddAttribution)
            {
                string watermarkString = "Created with the 3D Print Cost Calculator App";
                SizeF watermarkStringSize = fontBody.MeasureString(watermarkString);
                graphics.DrawString(watermarkString, fontBody, PdfBrushes.Black, new PointF((totalWidth - watermarkStringSize.Width) / 2, bounds.Height - watermarkStringSize.Height));
            }

            // Google Font Attribution
            // Added to About => Resources
            if (false)
            {
                string attributionString = "Roboto Google Font - License APACHE LICENSE, VERSION 2.0";
                SizeF attributionStringSize = fontBody.MeasureString(attributionString);
                graphics.DrawString(attributionString, fontBody, PdfBrushes.Black, new PointF((totalWidth - attributionStringSize.Width) / 2, bounds.Height - attributionStringSize.Height));
            }

            FileInfo info = new(target);
            document.Save(target);
            document.Close(true);
        }
        public static void ExportToPdf(List<Calculation3d> calculations, string target, CalculationExporterSettings settings, SfChart? chart, CultureInfo? culture = null) // Stream chartStream = null)
        {
            culture ??= CultureInfo.CurrentCulture;
            PdfDocument document = new();
            PdfPage page = document.Pages.Add();
            PdfGraphics graphics = page.Graphics;
            // Get bounds of the page
            RectangleF bounds = new(PointF.Empty, page.Graphics.ClientSize);

            PdfLayoutFormat layoutFormat = new()
            {
                Layout = PdfLayoutType.Paginate,
                PaginateBounds = bounds
            };

            //Create a new PdfTrueTypeFont instance
            /*
            PdfStandardFont fontUniBody = new(PdfFontFamily.Helvetica, 8);
            PdfStandardFont fontUniBodyUnderlined = new(PdfFontFamily.Helvetica, 8, PdfFontStyle.Underline);
            PdfStandardFont fontUniBodyBold = new(PdfFontFamily.Helvetica, 8, PdfFontStyle.Bold);
            PdfStandardFont fontUniTableContent = new(PdfFontFamily.Helvetica, 8);
            */
            //new PdfTrueTypeFont(new Font("Arial", 14));
            /**/
            string robotoFont = @"\Resources\Fonts\Roboto-Regular.ttf";
            PdfTrueTypeFont fontUniBody = new(new Font(robotoFont, 8), true);
            PdfTrueTypeFont fontUniBodyUnderlined = new(new Font(robotoFont, 8, FontStyle.Underline), true);
            PdfTrueTypeFont fontUniBodyBold = new(new Font(robotoFont, 8, FontStyle.Bold), true);
            PdfTrueTypeFont fontUniTableContent = new(new Font(robotoFont, 8), true);

            PdfFont fontBody = fontUniBody; //new PdfStandardFont(PdfFontFamily.Helvetica, 12);
            PdfFont fontBodyBold = fontUniBodyBold; //new PdfStandardFont(PdfFontFamily.Helvetica, 14, PdfFontStyle.Bold);
            PdfFont fontTableHeader = fontUniBodyBold; //new PdfStandardFont(PdfFontFamily.Helvetica, 12, PdfFontStyle.Bold);
            PdfFont fontTableContent = fontUniTableContent; //new PdfStandardFont(PdfFontFamily.Helvetica, 10);
            //PdfFont fontHeadline = fontUniHeadline; //new PdfStandardFont(PdfFontFamily.Helvetica, 22, PdfFontStyle.Bold);
            PdfFont fontBodyUnderlined = fontUniBodyUnderlined; //new PdfStandardFont(PdfFontFamily.Helvetica, 10, PdfFontStyle.Underline);

            float totalWidth = bounds.Width; // page.Size.Width;
            float totalHeight = bounds.Height; // page.Size.Height;

            float leftMargin = 20;
            float offsetY = 40;
            //float verticalSpacing = 14;

            float currentY = 0;
            //Draw the text
            //graphics.DrawString("Hello World!!!", font, PdfBrushes.Black, new PointF(0, 0));

#if DEBUG
            // Should mark the Center
            //graphics.DrawRectangle(PdfBrushes.LimeGreen, new RectangleF(new PointF(totalWidth / 2 - 1, currentY-4), new SizeF((float)(2), totalHeight)));
            //currentY += 8;
#endif

            // Add Copmany infos
            if (settings.AddCompanyInfo)
            {
                // Add Logo
                if (settings.AddLogo && settings?.Logo?.Length > 0)
                {
                    byte[] resizedImage = ImageResizer.ResizeImage(settings.Logo, settings.LogoWidth);
                    MemoryStream memStream = new(resizedImage);
                    PdfBitmap image = new(memStream);
                    graphics.DrawImage(image, new PointF(0, currentY));
                }
                // Add company infos
                string companyName = settings?.CompanyName;
                if (!string.IsNullOrEmpty(companyName))
                {
                    SizeF companyNameSize = fontBodyBold.MeasureString(companyName);

                    graphics.DrawString(companyName, fontBodyBold, PdfBrushes.Black, new PointF(totalWidth - companyNameSize.Width - leftMargin, currentY));
                    currentY += companyNameSize.Height;
                }

                string companyStreet = settings?.CompanyAddress;
                if (!string.IsNullOrEmpty(companyStreet))
                {
                    SizeF companyStreetSize = fontBody.MeasureString(companyStreet);

                    graphics.DrawString(companyStreet, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyStreetSize.Width - leftMargin, currentY));
                    currentY += companyStreetSize.Height;
                }

                string companyLocation = string.Format("{0} {1}", settings.CompanyZip, settings.CompanyCity);
                if (!string.IsNullOrEmpty(companyLocation))
                {
                    SizeF companyLocationSize = fontBody.MeasureString(companyLocation);

                    graphics.DrawString(companyLocation, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyLocationSize.Width - leftMargin, currentY));
                    currentY += companyLocationSize.Height;
                }
                // Add Vat
                if (settings.AddVatId)
                {
                    string companyVatId = settings.CompanyVat;
                    if (!string.IsNullOrEmpty(companyVatId))
                    {
                        SizeF companyVatIdSize = fontBody.MeasureString(companyVatId);

                        graphics.DrawString(companyVatId, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyVatIdSize.Width - leftMargin, currentY));
                        currentY += companyVatIdSize.Height;
                    }
                }

                // Add phone
                if (settings.AddPhoneNumber)
                {
                    string companyPhone = settings.CompanyPhone;
                    if (!string.IsNullOrEmpty(companyPhone))
                    {
                        SizeF companyPhoneSize = fontBody.MeasureString(companyPhone);

                        graphics.DrawString(companyPhone, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyPhoneSize.Width - leftMargin, currentY));
                        currentY += companyPhoneSize.Height;
                    }
                }
                // Add fax
                if (settings.AddFaxNumber)
                {
                    string companyFax = settings.CompanyFax;
                    if (!string.IsNullOrEmpty(companyFax))
                    {
                        var companyFaxSize = fontBody.MeasureString(companyFax);

                        graphics.DrawString(companyFax, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyFaxSize.Width - leftMargin, currentY));
                        currentY += companyFaxSize.Height;
                    }
                }
                // Add mail
                if (settings.AddEmail)
                {
                    string companyMail = settings.CompanyMail;
                    if (!string.IsNullOrEmpty(companyMail))
                    {
                        var companyMailSize = fontBody.MeasureString(companyMail);

                        graphics.DrawString(companyMail, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyMailSize.Width - leftMargin, currentY));
                        currentY += companyMailSize.Height;
                    }
                }
                // Add website
                if (settings.AddWebsite)
                {
                    string companyWebsite = settings.CompanyWebsite;
                    if (!string.IsNullOrEmpty(companyWebsite))
                    {
                        var companyWebsiteSize = fontBody.MeasureString(companyWebsite);

                        graphics.DrawString(companyWebsite, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyWebsiteSize.Width - leftMargin, currentY));
                        currentY += companyWebsiteSize.Height;
                    }
                }

            }

            // Customer
            var calculation = calculations.FirstOrDefault(calc => calc.Customer != null);
            if (settings.AddCustomer && calculation is not null)
            {
                if (settings.AddCompanyInfo)
                {

                    string companyInfoString = string.Format("{0}, {1}, {2} {3}", settings.CompanyName, settings.CompanyAddress, settings.CompanyZip, settings.CompanyCity);
                    var companyInfoStringSize = fontBodyUnderlined.MeasureString(companyInfoString);

                    graphics.DrawString(companyInfoString, fontBodyUnderlined, PdfBrushes.Black, 0, currentY += offsetY);
                    currentY += companyInfoStringSize.Height;
                }
                SizeF customerNameSize = fontBodyBold.MeasureString(calculation.Customer.FullName);
                graphics.DrawString(string.Format("{0}{1}", "", calculation.Customer.FullName), fontBodyBold, PdfBrushes.Black, 0, currentY); // += offsetY / 4);
                currentY += customerNameSize.Height;
                if (calculation.Customer.Addresses.Count > 0)
                {
                    customerNameSize = fontBody.MeasureString(calculation.Customer.FullName);
                    var address = calculation.Customer.Addresses[0];
                    graphics.DrawString(address.Street ?? string.Empty, fontBody, PdfBrushes.Black, 0, currentY);
                    currentY += customerNameSize.Height;

                    graphics.DrawString(string.Format("{0} {1}", address.Zip ?? string.Empty, address.City ?? string.Empty), fontBody, PdfBrushes.Black, 0, currentY);
                    currentY += customerNameSize.Height;

                    graphics.DrawString(address.CountryCode ?? string.Empty, fontBody, PdfBrushes.Black, 0, currentY);
                    currentY += customerNameSize.Height;
                }
            }

            // Offer info
            float offerRectangleHeight = 40;
            string offer = Strings.CalculationReport;
            SizeF offerSize = fontBodyBold.MeasureString(offer);

            graphics.DrawRectangle(PdfBrushes.LightGray, new RectangleF(new PointF(0, currentY += 60), new SizeF((float)(page.Size.Width - 2 * leftMargin), offerRectangleHeight)));
            graphics.DrawString(offer, fontBodyBold, PdfBrushes.Black, new RectangleF((float)(10), currentY + (offerRectangleHeight - offerSize.Height) / 2, (float)(page.Size.Width - 2 * leftMargin), offerRectangleHeight), new PdfStringFormat()
            {
                Alignment = PdfTextAlignment.Justify,
                TextDirection = PdfTextDirection.LeftToRight,
            });

            // Date
            if (settings.AddDate)
            {
                string dateString = settings.Date.ToShortDateString();
                SizeF dateStringSize = fontBodyBold.MeasureString(dateString);
                graphics.DrawString(dateString, fontBodyBold, PdfBrushes.Black, new RectangleF((float)(totalWidth - leftMargin - dateStringSize.Width), currentY + (40 - dateStringSize.Height) / 2, dateStringSize.Width, 40), new PdfStringFormat()
                {
                    Alignment = PdfTextAlignment.Left,
                });

            }
            currentY += 24;
            PdfGridStyle gridStyle = new()
            {
                BorderOverlapStyle = PdfBorderOverlapStyle.Overlap,
                CellPadding = new PdfPaddings(),
                CellSpacing = 0,
                Font = fontTableContent
            };
            PdfGridRowStyle headerStyle = new()
            {
                BackgroundBrush = PdfBrushes.DarkGray,
                TextBrush = PdfBrushes.White,
                Font = fontTableHeader
            };
            PdfGridRowStyle rowStyle = new()
            {
                BackgroundBrush = PdfBrushes.White, //new PdfBrush( (Color)retVal;
                TextBrush = PdfBrushes.Black,
                Font = fontTableContent
            };
            PdfGridRowStyle rowStyleAlternate = new()
            {
                BackgroundBrush = PdfBrushes.LightGray,
                TextBrush = PdfBrushes.Black,
                Font = fontTableContent
            };

            // Detail table 
            if (true)
            {
                PdfGrid pdfGridDetails = new()
                {
                    Style = gridStyle,
                    AllowRowBreakAcrossPages = true
                };

                pdfGridDetails.Columns.Add(5);
                pdfGridDetails.Columns[0].Width = 48;
                pdfGridDetails.Columns[2].Width = 92;
                pdfGridDetails.Columns[3].Width = 64;
                pdfGridDetails.Columns[4].Width = 64;

                pdfGridDetails.Headers.Add(1);
                PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                pdfGridHeader.Height = 24;

                pdfGridHeader.Cells[0].Value = Strings.PositionShort;
                pdfGridHeader.Cells[1].Value = Strings.Name;
                pdfGridHeader.Cells[2].Value = Strings.Quantity;
                pdfGridHeader.Cells[3].Value = Strings.Single;
                pdfGridHeader.Cells[4].Value = Strings.Total;

                foreach (PdfGridCell cell in pdfGridHeader.Cells)
                {
                    cell.StringFormat.Alignment = PdfTextAlignment.Left;
                    cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                    cell.Style.Borders.All = PdfPens.Transparent;
                }

                pdfGridHeader.Style = headerStyle;

                int i = 0;
                foreach (Calculation3d item in calculations)
                {
                    int alternate = i % 2;
                    PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                    pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                    pdfGridRow.Height = 20;

                    pdfGridRow.Cells[0].Value = (i + 1).ToString();
                    pdfGridRow.Cells[1].Value = string.Format("{0}", item.Name);
                    pdfGridRow.Cells[1].StringFormat.WordWrap = PdfWordWrapType.Word;

                    pdfGridRow.Cells[2].Value = string.Format("{0} {1}", item.TotalQuantity, item.TotalQuantity > 1 ? Strings.Pieces : Strings.Piece);
                    pdfGridRow.Cells[3].Value = string.Format("{0:c2}", item.CostsPerPiece);
                    pdfGridRow.Cells[4].Value = string.Format("{0:c2}", item.TotalCosts);
                    i++;
                }

                foreach (PdfGridRow row in pdfGridDetails.Rows)
                {
                    foreach (PdfGridCell cell in row.Cells)
                    {
                        cell.StringFormat.Alignment = PdfTextAlignment.Left;
                        cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                        cell.Style.Borders.All = PdfPens.Transparent;
                    }
                }
                float gridHeight = CalculateGridHeight(pdfGridDetails);
                // Detect page overlap
                if (currentY + gridHeight > bounds.Height)
                {
                    _ = document.Pages.Add();
                }

                _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                currentY += gridHeight;
            }

            if (document.Pages.Count > 1)
            {
                graphics = document.Pages[document.Pages.Count - 1].Graphics;
                //currentY = currentY - bounds.Height;
                currentY -= bounds.Height;
            }

            // Total
            float separatorRectangleHeight = 2;
            graphics.DrawRectangle(PdfBrushes.Black, new RectangleF(new PointF(0, currentY += 60), new SizeF((float)(page.Size.Width - 2 * leftMargin), separatorRectangleHeight)));
            currentY += separatorRectangleHeight;

            string totalText = Strings.Total;
            SizeF totalTextSize = fontBodyBold.MeasureString(totalText);
            graphics.DrawString(totalText, fontBodyBold, PdfBrushes.Black, new PointF(0, currentY));

            double totalPrice = calculations.Sum(calculation => calculation.TotalCosts);
            SizeF totalPriceSize = fontBodyBold.MeasureString(string.Format("{0:c2}", totalPrice));

            graphics.DrawString(string.Format("{0:c2}", totalPrice), fontBodyBold, PdfBrushes.Black, new PointF(totalWidth - totalPriceSize.Width - (leftMargin * 4), currentY));
            currentY += totalTextSize.Height;

            // Watermark
            if (settings.AddAttribution)
            {
                string watermarkString = "Created with the 3D Print Cost Calculator App";
                SizeF watermarkStringSize = fontBody.MeasureString(watermarkString);
                graphics.DrawString(watermarkString, fontBody, PdfBrushes.Black, new PointF((totalWidth - watermarkStringSize.Width) / 2 - leftMargin, totalHeight - 100));
            }

            // Google Font Attribution
            // Added to About => Resources
            if (false)
            {
                string attributionString = "Roboto Google Font - License APACHE LICENSE, VERSION 2.0";
                SizeF attributionStringSize = fontBody.MeasureString(attributionString);
                graphics.DrawString(attributionString, fontBody, PdfBrushes.Black, new PointF((totalWidth - attributionStringSize.Width) / 2, bounds.Height - attributionStringSize.Height));
            }
            // Add a single page for each calculation
            if (settings.AddExtendedCalcReportPage)
            {
                for (int i = 0; i < calculations.Count; i++)
                {
                    calculation = calculations[i];
                    page = document.Pages.Add();
                    graphics = page.Graphics;
                    currentY = 0;

                    // Add Copmany infos
                    if (settings.AddCompanyInfo)
                    {
                        // Add Logo
                        if (settings.AddLogo && settings?.Logo?.Length > 0)
                        {
                            byte[] resizedImage = ImageResizer.ResizeImage(settings.Logo, settings.LogoWidth);
                            MemoryStream memStream = new(resizedImage);
                            PdfBitmap image = new(memStream);
                            graphics.DrawImage(image, new PointF(0, currentY));
                        }
                        // Add company infos
                        string companyName = settings?.CompanyName;
                        if (!string.IsNullOrEmpty(companyName))
                        {
                            SizeF companyNameSize = fontBodyBold.MeasureString(companyName);

                            graphics.DrawString(companyName, fontBodyBold, PdfBrushes.Black, new PointF(totalWidth - companyNameSize.Width - leftMargin, currentY));
                            currentY += companyNameSize.Height;
                        }
                        string companyStreet = settings?.CompanyAddress;
                        if (!string.IsNullOrEmpty(companyStreet))
                        {
                            SizeF companyStreetSize = fontBody.MeasureString(companyStreet);

                            graphics.DrawString(companyStreet, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyStreetSize.Width - leftMargin, currentY));
                            currentY += companyStreetSize.Height;
                        }
                        string companyLocation = $"{settings.CompanyZip} {settings.CompanyCity}";
                        if (!string.IsNullOrEmpty(companyLocation))
                        {
                            SizeF companyLocationSize = fontBody.MeasureString(companyLocation);

                            graphics.DrawString(companyLocation, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyLocationSize.Width - leftMargin, currentY));
                            currentY += companyLocationSize.Height;
                        }
                        // Add Vat
                        if (settings.AddVatId)
                        {
                            string companyVatId = settings.CompanyVat;
                            if (!string.IsNullOrEmpty(companyVatId))
                            {
                                SizeF companyVatIdSize = fontBody.MeasureString(companyVatId);

                                graphics.DrawString(companyVatId, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyVatIdSize.Width - leftMargin, currentY));
                                currentY += companyVatIdSize.Height;
                            }
                        }
                        // Add phone
                        if (settings.AddPhoneNumber)
                        {
                            string companyPhone = settings.CompanyPhone;
                            if (!string.IsNullOrEmpty(companyPhone))
                            {
                                SizeF companyPhoneSize = fontBody.MeasureString(companyPhone);

                                graphics.DrawString(companyPhone, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyPhoneSize.Width - leftMargin, currentY));
                                currentY += companyPhoneSize.Height;
                            }
                        }
                        // Add fax
                        if (settings.AddFaxNumber)
                        {
                            string companyFax = settings.CompanyFax;
                            if (!string.IsNullOrEmpty(companyFax))
                            {
                                var companyFaxSize = fontBody.MeasureString(companyFax);

                                graphics.DrawString(companyFax, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyFaxSize.Width - leftMargin, currentY));
                                currentY += companyFaxSize.Height;
                            }
                        }
                        // Add mail
                        if (settings.AddEmail)
                        {
                            string companyMail = settings.CompanyMail;
                            if (!string.IsNullOrEmpty(companyMail))
                            {
                                var companyMailSize = fontBody.MeasureString(companyMail);

                                graphics.DrawString(companyMail, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyMailSize.Width - leftMargin, currentY));
                                currentY += companyMailSize.Height;
                            }
                        }
                        // Add website
                        if (settings.AddWebsite)
                        {
                            string companyWebsite = settings.CompanyWebsite;
                            if (!string.IsNullOrEmpty(companyWebsite))
                            {
                                var companyWebsiteSize = fontBody.MeasureString(companyWebsite);

                                graphics.DrawString(companyWebsite, fontBody, PdfBrushes.Black, new PointF(totalWidth - companyWebsiteSize.Width - leftMargin, currentY));
                                currentY += companyWebsiteSize.Height;
                            }
                        }
                    }
                    // Customer
                    if (settings.AddCustomer)
                    {
                        if (calculation.Customer != null)
                        {
                            if (settings.AddCompanyInfo)
                            {

                                string companyInfoString = $"{settings.CompanyName}, {settings.CompanyAddress}, {settings.CompanyZip} {settings.CompanyCity}";
                                SizeF companyInfoStringSize = fontBodyUnderlined.MeasureString(companyInfoString);

                                graphics.DrawString(companyInfoString, fontBodyUnderlined, PdfBrushes.Black, 0, currentY += offsetY);
                                currentY += companyInfoStringSize.Height;
                            }

                            SizeF customerNameSize = fontBodyBold.MeasureString(calculation.Customer.FullName);
                            graphics.DrawString($"{calculation.Customer.FullName}", fontBodyBold, PdfBrushes.Black, 0, currentY); // += offsetY / 4);
                            currentY += customerNameSize.Height;
                            if (calculation.Customer.Addresses.Count > 0)
                            {
                                customerNameSize = fontBody.MeasureString(calculation.Customer.FullName);
                                AndreasReitberger.Print3d.SQLite.CustomerAdditions.Address address = calculation.Customer.Addresses[0];
                                graphics.DrawString(address.Street ?? string.Empty, fontBody, PdfBrushes.Black, 0, currentY);
                                currentY += customerNameSize.Height;

                                graphics.DrawString($"{(address.Zip ?? string.Empty)} {(address.City ?? string.Empty)}", fontBody, PdfBrushes.Black, 0, currentY);
                                currentY += customerNameSize.Height;

                                graphics.DrawString(address.CountryCode ?? string.Empty, fontBody, PdfBrushes.Black, 0, currentY);
                                currentY += customerNameSize.Height;
                            }
                        }
                    }

                    // Offer info
                    offer = $"{Strings.Details} - {calculation.Name}";
                    offerSize = fontBodyBold.MeasureString(offer);

                    graphics.DrawRectangle(PdfBrushes.LightGray, new RectangleF(new PointF(0, currentY += 40), new SizeF((float)(page.Size.Width - 2 * leftMargin), 40)));
                    graphics.DrawString(offer, fontBodyBold, PdfBrushes.Black, new RectangleF(10, currentY + (40 - offerSize.Height) / 2, (float)(page.Size.Width - 2 * leftMargin), 40), new PdfStringFormat()
                    {
                        Alignment = PdfTextAlignment.Justify,
                        TextDirection = PdfTextDirection.LeftToRight,
                    });
                    // Total table 
                    if (true)
                    {
                        // Total Table
                        PdfGrid pdfGrid = new()
                        {
                            Style = gridStyle
                        };

                        pdfGrid.Columns.Add(4);

                        _ = pdfGrid.Headers.Add(1);
                        PdfGridRow pdfGridHeader = pdfGrid.Headers[0];
                        pdfGridHeader.Height = 24;

                        pdfGridHeader.Cells[0].Value = Strings.Name;
                        pdfGridHeader.Cells[1].Value = Strings.Quantity;
                        pdfGridHeader.Cells[2].Value = Strings.PrintTime;
                        pdfGridHeader.Cells[3].Value = Strings.Total;

                        foreach (PdfGridCell cell in pdfGridHeader.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }

                        pdfGridHeader.Style = headerStyle;

                        PdfGridRow pdfGridRow = pdfGrid.Rows.Add();
                        pdfGridRow.Style = rowStyle;
                        pdfGridRow.Height = 20;

                        pdfGridRow.Cells[0].Value = calculation.Name;
                        pdfGridRow.Cells[1].Value = calculation.TotalQuantity.ToString();
                        pdfGridRow.Cells[2].Value = string.Format("{0} h", calculation.TotalPrintTime);
                        pdfGridRow.Cells[3].Value = string.Format("{0:C}", calculation.TotalCosts);

                        foreach (PdfGridRow row in pdfGrid.Rows)
                        {
                            foreach (PdfGridCell cell in row.Cells)
                            {
                                cell.StringFormat.Alignment = PdfTextAlignment.Center;
                                cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                                cell.Style.Borders.All = PdfPens.Transparent;
                            }
                        }
                        _ = pdfGrid.Draw(page, new PointF(0, currentY += 64));
                    }
                    currentY += 36;
                    // Detail table 
                    if (settings.AddDetailedCostBreakdown)
                    {
                        string details = Strings.Details;
                        SizeF detailsStringSize = fontBodyBold.MeasureString(details);

                        //graphics.DrawString(details, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - detailsStringSize.Width) / 2) - leftMargin,
                        graphics.DrawString(details, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - detailsStringSize.Width * 2) / 2) - leftMargin,
                            currentY += 24 + detailsStringSize.Height, detailsStringSize.Width, detailsStringSize.Height), new PdfStringFormat()
                            {
                                Alignment = PdfTextAlignment.Justify,
                            });
                        // Create table
                        PdfGrid pdfGridDetails = new();
                        pdfGridDetails.Style = gridStyle;
                        // Prepare header
                        pdfGridDetails.Columns.Add(2);
                        _ = pdfGridDetails.Headers.Add(1);
                        PdfGridRow pdfGridHeader = pdfGridDetails.Headers[0];
                        pdfGridHeader.Height = 24;

                        pdfGridHeader.Cells[0].Value = Strings.Part;
                        pdfGridHeader.Cells[1].Value = Strings.Costs;

                        foreach (PdfGridCell cell in pdfGridHeader.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                        pdfGridHeader.Style = headerStyle;

                        // Fill table
                        int j = 0;
                        ObservableCollection<Calculation3dChartItem> costs = ChartElementTranslator.TranslateCostElementNames(PrintCalculator3d.GetCosts(calculation));
                        foreach (Calculation3dChartItem item in costs)
                        {
                            int alternate = j % 2;
                            PdfGridRow pdfGridRow = pdfGridDetails.Rows.Add();
                            pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                            pdfGridRow.Height = 20;

                            pdfGridRow.Cells[0].Value = item.Name;
                            pdfGridRow.Cells[1].Value = string.Format("{0:C}", item.Value);
                            j++;
                        }
                        foreach (PdfGridRow row in pdfGridDetails.Rows)
                        {
                            foreach (PdfGridCell cell in row.Cells)
                            {
                                cell.StringFormat.Alignment = PdfTextAlignment.Center;
                                cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                                cell.Style.Borders.All = PdfPens.Transparent;
                            }
                        }
                        float gridHeight = CalculateGridHeight(pdfGridDetails);
                        // Detect page overlap
                        if (currentY + gridHeight > bounds.Height)
                        {
                            _ = document.Pages.Add();
                        }

                        _ = pdfGridDetails.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                        currentY += gridHeight;
                    }

                    // File information
                    if (settings.AddFileList)
                    {
                        string files = Strings.Files;
                        SizeF filesStringSize = fontBodyBold.MeasureString(files);

                        //graphics.DrawString(files, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - filesStringSize.Width) / 2) - leftMargin,
                        graphics.DrawString(files, fontBodyBold, PdfBrushes.Black, new RectangleF(((totalWidth - filesStringSize.Width * 2) / 2) - leftMargin,
                            currentY += 24 + filesStringSize.Height, filesStringSize.Width, filesStringSize.Height), new PdfStringFormat()
                            {
                                Alignment = PdfTextAlignment.Justify,
                            });
                        // Crate table
                        PdfGrid pdfGridFiles = new();
                        pdfGridFiles.Style = gridStyle;
                        // Prepare header
                        pdfGridFiles.Columns.Add(5);
                        _ = pdfGridFiles.Headers.Add(1);
                        PdfGridRow pdfGridHeader = pdfGridFiles.Headers[0];
                        pdfGridHeader.Height = 24;

                        pdfGridHeader.Cells[0].Value = Strings.FileName;
                        pdfGridHeader.Cells[1].Value = Strings.Volume;
                        pdfGridHeader.Cells[2].Value = Strings.PrintTime;
                        pdfGridHeader.Cells[2].Value = Strings.Failrate;
                        pdfGridHeader.Cells[4].Value = Strings.Quantity;

                        foreach (PdfGridCell cell in pdfGridHeader.Cells)
                        {
                            cell.StringFormat.Alignment = PdfTextAlignment.Center;
                            cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                            cell.Style.Borders.All = PdfPens.Transparent;
                        }
                        pdfGridHeader.Style = headerStyle;

                        // Fill table
                        int j = 0;
                        foreach (File3d item in calculation.Files)
                        {
							IEnumerable<CalculationAttribute>? printTimes = calculation?.PrintTimes?.Where(f => f?.FileId == item?.Id);
							CalculationAttribute? calculatedFailTime = printTimes?.FirstOrDefault(f => f.Item == CalculationAttributeItem.FailRate);
							TimeSpan failTime = TimeSpan.FromHours(calculatedFailTime is null ? 0 : calculatedFailTime.Value);

                            int alternate = j % 2;
                            PdfGridRow pdfGridRow = pdfGridFiles.Rows.Add();
                            pdfGridRow.Style = alternate == 0 ? rowStyle : rowStyleAlternate;
                            pdfGridRow.Height = 20;
                            // If a weight is specified, use it to calculate the volume out of it.
                            if (item?.Volume <= 0 && item?.Weight?.Weight > 0)
                            {
                                item.Volume = (item?.Weight?.WeightInGramm / (calculation?.Material?.Density ?? 1)) ?? 0;
                            }
                            pdfGridRow.Cells[0].Value = item.Name;
                            pdfGridRow.Cells[1].Value = string.Format("{0:N2} cm³", item.Volume);
							pdfGridRow.Cells[2].Value = TimeSpan.FromHours(item.PrintTime).ToString();
							pdfGridRow.Cells[3].Value = $"+ {new TimeSpan(failTime.Days, failTime.Hours, failTime.Minutes, failTime.Seconds)}";
                            pdfGridRow.Cells[4].Value = item.Quantity.ToString();
                            j++;
                        }

                        foreach (PdfGridRow row in pdfGridFiles.Rows)
                        {
                            foreach (PdfGridCell cell in row.Cells)
                            {
                                cell.StringFormat.Alignment = PdfTextAlignment.Center;
                                cell.StringFormat.LineAlignment = PdfVerticalAlignment.Middle;
                                cell.Style.Borders.All = PdfPens.Transparent;
                            }
                        }
                        float gridHeight = CalculateGridHeight(pdfGridFiles);
                        // Detect page overlap
                        if (currentY + gridHeight > bounds.Height)
                        {
                            _ = document.Pages.Add();
                        }

                        _ = pdfGridFiles.Draw(page, new PointF(0, currentY += 24), layoutFormat);
                        currentY += gridHeight;
                    }

                    // Watermark
                    if (settings.AddAttribution)
                    {
                        string watermarkString = "Created with the 3D Print Cost Calculator App";
                        SizeF watermarkStringSize = fontBody.MeasureString(watermarkString);
                        graphics.DrawString(watermarkString, fontBody, PdfBrushes.Black, new PointF((totalWidth - watermarkStringSize.Width) / 2, bounds.Height - watermarkStringSize.Height));
                    }
                }
                if (calculations.Count > 0)
                {
                    graphics = document.Pages[document.Pages.Count - 1].Graphics;
                    currentY -= bounds.Height;
                }
            }

            FileInfo info = new(target);
            document.Save(target);
            document.Close(true);
        }

        static float CalculateGridHeight(PdfGrid pdfGrid)
        {
            //Create a new document.
            PdfDocument doc = new();
            //Add a page
            PdfPage page = doc.Pages.Add();
            //Create Pdf graphics for the page
            //PdfGraphics graphics = page.Graphics;
            //Draw the table
            PdfLayoutResult result = pdfGrid.Draw(page, new PointF(0, 0));
            float height = result.Bounds.Height;
            //Close the document
            doc.Close();
            return height;
        }
        #endregion
    }
}
