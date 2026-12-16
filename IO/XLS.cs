namespace Solution.IO;
public class XLS
{
    public void WriteToFile(string sFileXLS, IWorkbook hssfworkbook)
    {
        using FileStream file = new FileStream(sFileXLS, FileMode.Create, FileAccess.Write, FileShare.None);
        hssfworkbook.Write(file, leaveOpen: true);
    }

    public byte[] Write(IWorkbook hssfworkbook)
    {
        using MemoryStream oM = new MemoryStream();
        hssfworkbook.Write(oM, leaveOpen: true);
        return oM.ToArray();
    }

    public List<int>? GetColumns(ISheet sheet, string[] oColumnName)
    {
        IRow row = sheet.GetRow(0);
        List<int> oList = new List<int>();
        for (int j = 0; j < oColumnName.Length; j++)
        {
            for (int i = 0; i < row.LastCellNum; i++)
            {
                if (oColumnName[j].ToLower().Trim().Equals(row.GetCell(i).ToString().ToLower().Trim()))
                    oList.Add(i);
            }
        }
        if (oList.Count == oColumnName.Length)
            return oList;
        return null;
    }

    public HSSFWorkbook NewFile()
    {
        HSSFWorkbook workbook = new();
        workbook.CreateSheet("Foglio 1");
        return workbook;
    }

    public XSSFWorkbook NewFileXLSX()
    {
        XSSFWorkbook workbook = new();
        workbook.CreateSheet("Foglio 1");
        return workbook;
    }

    public HSSFWorkbook ReadFromFile(string sFileXLS)
    {
        using FileStream fs = new FileStream(sFileXLS, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new HSSFWorkbook(fs);
    }

    public HSSFWorkbook ReadFromStream(Stream oFile)
    {
        try
        {
            HSSFWorkbook oH = new HSSFWorkbook(oFile);
            return oH;
        }
        catch (IOException)
        {
            throw;
        }
    }

    public XSSFWorkbook ReadFromFileXLSX(string sFileXLSX)
    {
        using FileStream fs = new FileStream(sFileXLSX, FileMode.Open, FileAccess.Read, FileShare.Read);
        return new XSSFWorkbook(fs);
    }

    public XSSFWorkbook ReadFromStreamXLSX(Stream oFile)
    {
        try
        {
            XSSFWorkbook oH = new XSSFWorkbook(oFile);
            return oH;
        }
        catch (IOException)
        {
            throw;
        }
    }
    public async Task<XSSFWorkbook> ReadFromStreamXLSXAsync(Stream stream)
    {
        using (var memoryStream = new MemoryStream())
        {
            await stream.CopyToAsync(memoryStream);
            memoryStream.Position = 0;
            return new XSSFWorkbook(memoryStream);
        }
    }
    public string GetValue(ICell oCell)
    {
        if (oCell == null)
            return null;
        if (oCell.CellType == CellType.Numeric)
            return oCell.NumericCellValue.ToString();
        return oCell.StringCellValue;
    }

    public DateTime? GetDate(ICell oCell)
    {
        try
        {
            return oCell.DateCellValue;
        }
        catch
        {
            return new DateTime(Convert.ToInt32(oCell.StringCellValue.Substring(6, 4)), Convert.ToInt32(oCell.StringCellValue.Substring(3, 2)), Convert.ToInt32(oCell.StringCellValue.Substring(0, 2)));
        }
    }

    public void esportaExcel(DataTable dt, ref ISheet sheet)
    {
        int iRiga = 1;
        int iMaxLCols = dt.Columns.Count;
        try
        {
            IRow row = sheet.CreateRow(0);
            for (int j = 0; j < iMaxLCols; j++)
            {
                ICell cell = row.CreateCell(j);
                cell.SetCellValue(dt.Columns[j].ColumnName);
            }
            ICellStyle style1 = sheet.Workbook.CreateCellStyle();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                // Create a row and put some cells in it. Rows are 0 based.
                row = sheet.CreateRow(iRiga + i);
                object[] oValues = dt.Rows[i].ItemArray;
                //bool bIsNew = false;
                for (int j = 0; j < iMaxLCols; j++)
                {
                    // Create a cell and put a date value in it.  The first cell is not styled as a date.
                    ICell cell = row.CreateCell(j);
                    if (j < oValues.Length)
                    {
                        cell.SetCellValue(SanitizeExcelText(oValues[j]?.ToString()));
                    }
                    //if (bIsNew)
                    //    cell.CellStyle = style1;
                }
            }
        }
        catch (Exception)
        {
            throw;
        }
    }

    public DataTable GetDataTable(ISheet sheet)
    {
        DataTable dt = new DataTable();

        //FileStream fs = new FileStream(filepath, FileMode.Open, FileAccess.Read);
        //HSSFWorkbook workbook = new HSSFWorkbook(fs, true);
        //ISheet sheet = workbook.GetSheet(workbook.Workbook.GetSheetName(0));



        int columnsTotal = sheet.GetRow(0).Cells.Count;
        int ir = 0;

        for (IEnumerator ie = sheet.GetRowEnumerator(); ie.MoveNext();)
        {
            IRow dataRow = (IRow)ie.Current;
            DataRow tableRow = dt.NewRow();

            for (int i = 0; i < columnsTotal; i++)
            {
                ICell cell = dataRow.GetCell(i);
                string value = null;
                try
                {
                    if (cell != null)
                    {
                        switch (cell.CellType)
                        {
                            case CellType.Numeric: // Numeric type
                                if (DateUtil.IsCellDateFormatted(cell))
                                    value = cell.DateCellValue.ToString();
                                else
                                    value = cell.NumericCellValue.ToString();
                                break;

                            default: // String type
                                value = cell.StringCellValue;
                                break;
                        }
                    }
                }
                catch
                {
                }

                if (ir == 0)
                {
                    dt.Columns.Add(value);
                }
                else
                {
                    tableRow[i] = value;
                }
            }
            if (ir > 0)
                dt.Rows.Add(tableRow);
            ir++;
        }
        return dt;
    }

    public byte[]? GetXLSFromDatatable(DataTable dt, int numCol, bool showColumnName = false)
    {
        byte[]? fileExcel = null;
        try
        {
            int iRiga = 0;
            int iMaxLCols = numCol;
            using HSSFWorkbook workbook = this.NewFile();
            ISheet sheet = workbook.GetSheet("Foglio 1");
            ICellStyle style1 = workbook.CreateCellStyle();


            if (showColumnName)
            {
                ICellStyle style0 = workbook.CreateCellStyle();

                IFont font0 = workbook.CreateFont();
                font0.Color = NPOI.HSSF.Util.HSSFColor.White.Index;
                style0.SetFont(font0);
                style0.FillForegroundColor = IndexedColors.CornflowerBlue.Index;
                style0.FillPattern = FillPattern.SolidForeground;

                IRow row = sheet.CreateRow(0);
                int iCol = 0;
                foreach (DataColumn c in dt.Columns)
                {
                    ICell cell = row.CreateCell(iCol);
                    cell.SetCellValue(c.ColumnName);
                    cell.CellStyle = style0;

                    iCol++;
                }

                iRiga = 1;
            }

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                IRow row = sheet.CreateRow(iRiga + i);
                object[] oValues = dt.Rows[i].ItemArray;
                bool bIsNew = false; //DateTime.Parse(oDT.Rows[i]["createdon"].ToString()) >= DateTime.Parse(Params) ? true : false;
                for (int j = 0; j < iMaxLCols; j++)
                {
                    ICell cell = row.CreateCell(j);
                    if (j < oValues.Length)
                    {
                        cell.SetCellValue(SanitizeExcelText(oValues[j]?.ToString()));
                    }
                    if (bIsNew)
                        cell.CellStyle = style1;
                }
            }
            fileExcel = this.Write(workbook);
        }
        catch (Exception ex)
        {
        }
        return fileExcel;
    }

    private static string SanitizeExcelText(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        string trimmed = value.TrimStart();
        if (trimmed.Length == 0)
            return value;
        char first = trimmed[0];
        if (first is '=' or '@' or '\t' or '\r')
            return "'" + value;
        if ((first is '+' or '-') && !decimal.TryParse(trimmed, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out _))
            return "'" + value;
        return value;
    }

    private static string SanitizeCsvCell(object? value, string separator = ";")
    {
        string text = value?.ToString() ?? string.Empty;
        // Neutralizza CSV Formula Injection (=, +, -, @, TAB, CR) anche preceduti da spazi
        string trimmed = text.TrimStart();
        if (trimmed.Length > 0 && (trimmed[0] == '=' || trimmed[0] == '+' || trimmed[0] == '-' || trimmed[0] == '@' || text[0] == '\t' || text[0] == '\r'))
            text = "'" + text;

        if (text.Contains(separator) || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
            return "\"" + text.Replace("\"", "\"\"") + "\"";

        return text;
    }

    public byte[] returnCSVfromDatatable(DataTable dt)
    {
        int nRows = dt.Rows.Count;
        int nCols = dt.Columns.Count;
        var sb = new StringBuilder();

        for (int iRows = 0; iRows < nRows; iRows++)
        {
            for (int iCols = 0; iCols < nCols; iCols++)
            {
                if (iCols > 0)
                    sb.Append(';');
                sb.Append(SanitizeCsvCell(dt.Rows[iRows][iCols], ";"));
            }
            sb.Append('\n');
        }

        return Encoding.GetEncoding("iso-8859-1").GetBytes(sb.ToString());
    }

    public byte[] GetXLSXFromDatatable(DataTable dt, int numCol, bool showColumnName = false)
    {
        byte[] fileExcel = null;
        try
        {
            int iRiga = 0;
            int iMaxLCols = numCol;
            using XSSFWorkbook workbook = this.NewFileXLSX();
            ISheet sheet = workbook.GetSheet("Foglio 1");
            ICellStyle style1 = workbook.CreateCellStyle();

            if (showColumnName)
            {
                ICellStyle style0 = workbook.CreateCellStyle();

                IFont font0 = workbook.CreateFont();
                font0.Color = NPOI.HSSF.Util.HSSFColor.White.Index;
                style0.SetFont(font0);
                style0.FillForegroundColor = IndexedColors.CornflowerBlue.Index;
                style0.FillPattern = FillPattern.SolidForeground;

                IRow row = sheet.CreateRow(0);
                int iCol = 0;
                for (int j = 0; j < iMaxLCols; j++)
                {
                    ICell cell = row.CreateCell(iCol);
                    cell.SetCellValue(dt.Columns[j].ColumnName);
                    cell.CellStyle = style0;

                    iCol++;
                }

                iRiga = 1;
            }

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                IRow row = sheet.CreateRow(iRiga + i);
                object[] oValues = dt.Rows[i].ItemArray;
                bool bIsNew = false; //DateTime.Parse(oDT.Rows[i]["createdon"].ToString()) >= DateTime.Parse(Params) ? true : false;
                for (int j = 0; j < iMaxLCols; j++)
                {
                    ICell cell = row.CreateCell(j);
                    if (j < oValues.Length)
                    {
                        cell.SetCellValue(SanitizeExcelText(oValues[j]?.ToString()));
                    }
                    if (bIsNew)
                        cell.CellStyle = style1;
                }
            }
            fileExcel = this.Write(workbook);
        }
        catch (Exception ex)
        {
        }
        return fileExcel;
    }

    /// <summary>
    /// Deletes empty rows from the end of the given worksheet
    /// </summary>
    public ISheet DeleteEmptyRows(ISheet worksheet)
    {
        ISheet _sheet = worksheet;

        for (int i = 0; i <= worksheet.LastRowNum; i++)
        {
            var row = worksheet.GetRow(i);

            if (row != null && this.IsEmptyRow(row))
                _sheet.RemoveRow(row);

        }
        //Console.WriteLine("FINE");

        return _sheet;
    }

    public bool IsEmptyRow(IRow? row)
    {
        if (row == null)
            return true;
        return (row.Cells.Where(x => String.IsNullOrEmpty(x.ToString())).Count() == row.Cells.Count);
    }

    public DataTable ConvertCSVtoDataTable(string strFilePath, char sSeparator = ';', bool bAutoGenerateProgressiveColumn = false)
    {
        DataTable dt = new DataTable();
        using StreamReader sr = new StreamReader(strFilePath);
        if (!bAutoGenerateProgressiveColumn)
        {
            string? headerLine = sr.ReadLine();
            if (headerLine != null)
            {
                string[] headers = headerLine.Split(sSeparator);
                foreach (string header in headers)
                {
                    dt.Columns.Add(header);
                }
            }
        }
        while (!sr.EndOfStream)
        {
            string? line = sr.ReadLine();
            if (line == null)
                continue;
            string[] row = line.Split(sSeparator);
            if (dt.Columns == null || dt.Columns.Count == 0)
            {
                for (int indexColumn = 0; indexColumn < row.Length; indexColumn++)
                {
                    dt.Columns.Add("Colonna" + (indexColumn + 1).ToString());
                }
            }
            DataRow dr = dt.NewRow();
            int maxCols = Math.Min(row.Length, dt.Columns.Count);
            for (int i = 0; i < maxCols; i++)
            {
                dr[i] = row[i];
            }
            dt.Rows.Add(dr);
        }
        return dt;
    }

    public string ConvertDataTableToCSV(DataTable oDT, string sSeparator = ";", bool bAutoGenerateColumn = true)
    {
        StringBuilder sb = new StringBuilder();
        List<string> columnNames = new List<string>();
        if (bAutoGenerateColumn)
        {
            foreach (DataColumn col in oDT.Columns)
            {
                columnNames.Add(SanitizeCsvCell(col.ColumnName, sSeparator));
            }
            sb.AppendLine(string.Join(sSeparator, columnNames));
        }
        foreach (DataRow row in oDT.Rows)
        {
            List<string> sList = row.ItemArray.Select(y => SanitizeCsvCell(y, sSeparator)).ToList();
            string newLine = string.Join(sSeparator, sList);
            sb.AppendLine(newLine);
        }
        return sb.ToString();
    }
}
