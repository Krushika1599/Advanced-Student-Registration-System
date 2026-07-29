using System;
using System.Data;
using System.IO;
using System.Web;
using ClosedXML.Excel;

namespace StudentRegistrationSystem.Helpers
{
    /// <summary>
    /// Exports a DataTable of student records to a formatted .xlsx workbook using ClosedXML.
    /// </summary>
    public static class ExcelExporter
    {
        #region Export

        /// <summary>
        /// Builds a formatted workbook from the given DataTable and streams it to the response.
        /// </summary>
        public static void ExportToExcel(DataTable table, string fileName, HttpResponse response)
        {
            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add(table, "Students");

                // Bold header row
                var headerRow = ws.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.FromHtml("#4361ee");
                headerRow.Style.Font.FontColor = XLColor.White;

                // Borders for all used cells
                var usedRange = ws.RangeUsed();
                usedRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                usedRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                // Fixed column widths (avoids AdjustToContents(), which pulls in
                // SixLabors.Fonts for glyph-width measurement - if that assembly
                // isn't deployed to /bin, the whole export throws a
                // FileNotFoundException/FileLoadException before anything is written).
                foreach (IXLColumn col in ws.Columns())
                {
                    col.Width = 22;
                }
                // A couple of columns are predictably longer/shorter than the default -
                // adjust as needed for your actual column order.
                if (table.Columns.Contains("Email")) ws.Column(table.Columns["Email"].Ordinal + 1).Width = 32;
                if (table.Columns.Contains("Address")) ws.Column(table.Columns["Address"].Ordinal + 1).Width = 40;
                if (table.Columns.Contains("Semester")) ws.Column(table.Columns["Semester"].Ordinal + 1).Width = 10;

                // Format any Date column
                foreach (DataColumn col in table.Columns)
                {
                    if (col.DataType == typeof(DateTime))
                    {
                        int colIndex = col.Ordinal + 1;
                        ws.Column(colIndex).Style.DateFormat.Format = "dd-MMM-yyyy hh:mm tt";
                    }
                }

                response.Clear();
                response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                response.AddHeader("content-disposition", "attachment;filename=" + fileName);

                using (MemoryStream ms = new MemoryStream())
                {
                    workbook.SaveAs(ms);
                    response.BinaryWrite(ms.ToArray());
                }
                response.End();
            }
        }

        #endregion
    }
}