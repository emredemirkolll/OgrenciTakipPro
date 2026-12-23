using ClosedXML.Excel;

namespace OgrenciTakip.UI;

public static class ExcelExport
{
    public static void Save(DataGridView grid, string path, string sheetName)
    {
        using var book = new XLWorkbook();
        var sheet = book.Worksheets.Add(sheetName);
        for (int c = 0; c < grid.Columns.Count; c++)
        {
            sheet.Cell(1, c + 1).Value = grid.Columns[c].HeaderText;
            for (int r = 0; r < grid.Rows.Count; r++)
                sheet.Cell(r + 2, c + 1).Value = XLCellValue.FromObject(grid.Rows[r].Cells[c].Value);
        }
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
        book.SaveAs(path);
    }
}
