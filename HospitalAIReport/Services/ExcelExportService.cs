using ClosedXML.Excel;
using HospitalAIReport.Models;
using System.Globalization;

namespace HospitalAIReport.Services;

public class ExcelExportService
{
    public MemoryStream Export(ReportResult report)
    {
        using var workbook = new XLWorkbook();

        var sheet = workbook.Worksheets.Add("Report");

        int columnCount = report.Columns.Count;

        if (columnCount == 0)
        {
            throw new InvalidOperationException(
                "Report has no columns.");
        }

        // Report title
        sheet.Cell(1, 1).Value = report.Title;

        if (columnCount > 1)
        {
            sheet.Range(1, 1, 1, columnCount).Merge();
        }

        var title = sheet.Range(1, 1, 1, columnCount);

        title.Style.Font.Bold = true;
        title.Style.Font.FontSize = 16;

        title.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        sheet.Row(1).Height = 32;

        // Report information
        sheet.Cell(2, 1).Value = report.IsTruncated
            ? $"عدد الصفوف المصدرة: {report.Rows.Count} (نتائج جزئية)"
            : $"عدد الصفوف: {report.Rows.Count}";

        if (columnCount > 1)
        {
            sheet.Range(2, 1, 2, columnCount).Merge();
        }

        // Create column headers
        for (int i = 0; i < columnCount; i++)
        {
            sheet.Cell(3, i + 1).Value =
                report.Columns[i].Title;
        }

        var header = sheet.Range(3, 1, 3, columnCount);

        header.Style.Fill.BackgroundColor =
            XLColor.FromHtml("#594AE2");

        header.Style.Font.FontColor = XLColor.White;

        header.Style.Font.Bold = true;

        header.Style.Alignment.Horizontal =
            XLAlignmentHorizontalValues.Center;

        sheet.Row(3).Height = 25;

        // Write report data
        for (int rowIndex = 0;
             rowIndex < report.Rows.Count;
             rowIndex++)
        {
            var row = report.Rows[rowIndex];

            for (int colIndex = 0;
                 colIndex < columnCount;
                 colIndex++)
            {
                var cell = sheet.Cell(
                    rowIndex + 4,
                    colIndex + 1
                );

                SetCellValue(
                    cell,
                    row.Values[colIndex]
                );
            }

            var rowRange = sheet.Range(
                rowIndex + 4,
                1,
                rowIndex + 4,
                columnCount
            );

            if (rowIndex % 2 == 0)
            {
                rowRange.Style.Fill.BackgroundColor =
                    XLColor.FromHtml("#F4F4F8");
            }
        }

        // Adjust column widths
        sheet.Columns(1, columnCount).AdjustToContents();

        foreach (var column in sheet.Columns(1, columnCount))
        {
            column.Width = Math.Clamp(
                column.Width,
                15,
                50
            );
        }

        // Freeze headers
        sheet.SheetView.FreezeRows(3);

        // Add header filters
        if (report.Rows.Count > 0)
        {
            sheet.Range(
                3,
                1,
                report.Rows.Count + 3,
                columnCount
            ).SetAutoFilter();
        }

        // Generate Excel file in memory
        var stream = new MemoryStream();

        try
        {
            workbook.SaveAs(stream);

            stream.Position = 0;

            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    private static void SetCellValue(
        IXLCell cell,
        object? value)
    {
        switch (value)
        {
            case null:
                break;

            case DateTime date:

                cell.Value = date;

                cell.Style.DateFormat.Format =
                    date.TimeOfDay == TimeSpan.Zero
                        ? "dd/mm/yyyy"
                        : "dd/mm/yyyy hh:mm";

                break;

            case decimal number:

                cell.Value = number;

                cell.Style.NumberFormat.Format =
                    "#,##0.00";

                break;

            case double number:

                cell.Value = number;

                cell.Style.NumberFormat.Format =
                    "#,##0.00";

                break;

            case float number:

                cell.Value = number;

                break;

            case byte or short or int:

                cell.Value = Convert.ToInt32(value);

                break;

            case long number:

                if (number >= 1_000_000_000_000_000L ||
                    number <= -1_000_000_000_000_000L)
                {
                    cell.Value = number.ToString(
                        CultureInfo.InvariantCulture);
                }
                else
                {
                    cell.Value = number;
                }

                break;

            case bool boolean:

                cell.Value = boolean;

                break;

            default:

                cell.Value = value.ToString() ?? "";

                break;
        }
    }
}