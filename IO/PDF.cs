namespace Solution.IO;
public class PDF
{
    public PDF() { }

    public PdfReader Open(string sFileInput)
    {
        return new PdfReader(sFileInput);
    }


    //public MemoryStream GetPages(string sourcePdfPath, IList<int> neededPages)
    //{
    //    var sourceDocumentStream = new FileStream(sourcePdfPath, FileMode.Open, FileAccess.Read);
    //    //var sourceDocumentStream = new MemoryStream();//(sourcePdfPath, FileMode.Open);
    //    var destinationDocumentStream = new MemoryStream();//(outputPdfPath, FileMode.Create);
    //    //var destinationDocumentStream = new FileStream(outputPdfPath, FileMode.Create);
    //    var pdfConcat = new PdfConcatenate(destinationDocumentStream);

    //    var pdfReader = new PdfReader(sourceDocumentStream);
    //    pdfReader.SelectPages(neededPages);
    //    pdfConcat.AddPages(pdfReader);

    //    pdfReader.Close();
    //    pdfConcat.Close();
    //    return destinationDocumentStream;
    //}

    //public MemoryStream GetPages(byte[] inputByteArray, IList<int> neededPages)
    //{
    //    MemoryStream sourceDocumentStream = new MemoryStream(inputByteArray);
    //    var destinationDocumentStream = new MemoryStream();//(outputPdfPath, FileMode.Create);
    //    var pdfConcat = new PdfConcatenate(destinationDocumentStream);

    //    var pdfReader = new PdfReader(sourceDocumentStream);
    //    pdfReader.SelectPages(neededPages);
    //    pdfConcat.AddPages(pdfReader);

    //    pdfReader.Close();
    //    pdfConcat.Close();
    //    return destinationDocumentStream;
    //}

    //public string ReadTextFromPage(PdfReader oFile, int idPage)
    //{
    //    string strText = string.Empty;
    //    if (idPage <= oFile.NumberOfPages)
    //    {
    //        ITextExtractionStrategy its = new iTextSharp.text.pdf.parser.SimpleTextExtractionStrategy();
    //        String s = PdfTextExtractor.GetTextFromPage(oFile, idPage, its);
    //        s = Encoding.UTF8.GetString(ASCIIEncoding.Convert(Encoding.Default, Encoding.UTF8, Encoding.Default.GetBytes(s)));
    //        strText = strText + s;
    //    }
    //    return strText;
    //}

    //public string ReadPdfFile(string sFileInput)
    //{
    //    PdfReader reader2 = new PdfReader(sFileInput);
    //    string strText = string.Empty;

    //    for (int page = 1; page <= reader2.NumberOfPages; page++)
    //    {
    //        ITextExtractionStrategy its = new iTextSharp.text.pdf.parser.SimpleTextExtractionStrategy();
    //        PdfReader reader = new PdfReader(sFileInput);
    //        String s = PdfTextExtractor.GetTextFromPage(reader, page, its);

    //        s = Encoding.UTF8.GetString(ASCIIEncoding.Convert(Encoding.Default, Encoding.UTF8, Encoding.Default.GetBytes(s)));
    //        strText = strText + s;
    //        reader.Close();
    //    }
    //    return strText;
    //}

    public void CopyPage(string sFileInput, int pageNumber, string sFileOutput)
    {
        PdfReader reader = new PdfReader(sFileInput);
        try
        {
            iTextSharp.text.Rectangle size = reader.GetPageSizeWithRotation(pageNumber);
            Document document = new Document(size);
            using FileStream output = new FileStream(sFileOutput, FileMode.Create, FileAccess.Write);
            PdfWriter writer = PdfWriter.GetInstance(document, output);
            document.AddTitle("Cedolino");
            document.AddSubject("Generatore Automatico");
            document.Open();
            PdfContentByte cb = writer.DirectContent;
            document.NewPage();
            PdfImportedPage page = writer.GetImportedPage(reader, pageNumber);
            cb.AddTemplate(page, 0, 0);
            document.Close();
        }
        finally
        {
            reader.Close();
        }
    }

    /// <summary>
    /// Create a new pdf file getting only a list of pages specified form another pdf file.
    /// </summary>
    /// <param name="sFileInput">Path of the pdf file input.(Where pages are taken).</param>
    /// <param name="sFileOutput">Path of the new pdf file to be saved.</param>
    /// <param name="neededPages">List of the pages to be copied from input pdf file to the output pdf file.</param>
    public void CreatePdfFromDifferentPages(string sFileInput, string sFileOutput, IList<int> neededPages)
    {
        using var fs = new FileStream(sFileOutput, FileMode.Create);
        using var document = new Document();
        using var copy = new PdfSmartCopy(document, fs);
        document.Open();
        PdfReader? reader = null;
        try
        {
            reader = new PdfReader(sFileInput);
            foreach (int page in neededPages)
            {
                copy.AddPage(copy.GetImportedPage(reader, page));
            }
        }
        finally
        {
            reader?.Close();
            document.Close();
        }
    }

    public List<string>? GetFields(string sFilename)
    {
        List<string> oList = new List<string>();
        if (!File.Exists(sFilename))
            return null;
        using PdfReader reader = new PdfReader(sFilename);
        AcroFields oFieldsPDf = reader.AcroFields;
        foreach (KeyValuePair<string, AcroFields.Item> oItem in oFieldsPDf.Fields)
        {
            oList.Add(oItem.Key);
        }
        return oList;
    }

    public List<string> GetFields(byte[] oFilePDF)
    {
        List<string> oList = new List<string>();
        using PdfReader reader = new PdfReader(oFilePDF);
        AcroFields oFieldsPDf = reader.AcroFields;
        foreach (KeyValuePair<string, AcroFields.Item> oItem in oFieldsPDf.Fields)
        {
            oList.Add(oItem.Key);
        }
        return oList;
    }


    public void Write(string sFileInput, string sFileOutput, GCollection<string, string> oFileds)
    {
        if (!File.Exists(sFileInput))
            return;
        using PdfReader reader = new PdfReader(sFileInput);
        using FileStream outputStream = new FileStream(sFileOutput, FileMode.Create, FileAccess.Write, FileShare.None);
        using PdfStamper pdfStamper = new PdfStamper(reader, outputStream);
        AcroFields oFieldsPDf = pdfStamper.AcroFields;
        oFieldsPDf.GenerateAppearances = true;
        foreach (KeyValuePair<string, AcroFields.Item> oItem in oFieldsPDf.Fields)
        {
            if (oFileds.ContainsKey(oItem.Key))
            {
                oFieldsPDf.SetField(oItem.Key, oFileds[oItem.Key]);
            }
        }
        pdfStamper.FormFlattening = true;
    }

    public void WriteImage(string sFileInput, string sFileOutput, SkiaSharp.SKBitmap oImage, float x, float y)
    {
        using Stream inputPdfStream = new FileStream(sFileInput, FileMode.Open, FileAccess.Read, FileShare.Read);
        using Stream outputPdfStream = new FileStream(sFileOutput, FileMode.Create, FileAccess.Write, FileShare.None);
        using var reader = new PdfReader(inputPdfStream);
        using var stamper = new PdfStamper(reader, outputPdfStream);
        var pdfContentByte = stamper.GetOverContent(1);
        iTextSharp.text.Image oI = iTextSharp.text.Image.GetInstance(oImage, iTextSharp.text.BaseColor.White);
        oI.SetAbsolutePosition(x, y);
        pdfContentByte.AddImage(oI);
    }

    public void MergeFiles(string destinationFile, string[] sourceFiles)
    {
        if (sourceFiles == null || sourceFiles.Length == 0)
            throw new ArgumentException("At least one source PDF file is required.", nameof(sourceFiles));

        var readers = new List<PdfReader>(sourceFiles.Length);
        try
        {
            PdfReader reader = new PdfReader(sourceFiles[0]);
            readers.Add(reader);
            int n = reader.NumberOfPages;

            using FileStream fs = new FileStream(destinationFile, FileMode.Create, FileAccess.Write, FileShare.None);
            using Document document = new Document(reader.GetPageSizeWithRotation(1));
            using PdfWriter writer = PdfWriter.GetInstance(document, fs);
            document.Open();
            PdfContentByte cb = writer.DirectContent;

            int f = 0;
            while (f < sourceFiles.Length)
            {
                for (int i = 1; i <= n; i++)
                {
                    document.SetPageSize(reader.GetPageSizeWithRotation(i));
                    document.NewPage();
                    PdfImportedPage page = writer.GetImportedPage(reader, i);
                    int rotation = reader.GetPageRotation(i);
                    if (rotation == 90 || rotation == 270)
                        cb.AddTemplate(page, 0, -1f, 1f, 0, 0, reader.GetPageSizeWithRotation(i).Height);
                    else
                        cb.AddTemplate(page, 1f, 0, 0, 1f, 0, 0);
                }
                f++;
                if (f < sourceFiles.Length)
                {
                    reader = new PdfReader(sourceFiles[f]);
                    readers.Add(reader);
                    n = reader.NumberOfPages;
                }
            }
            document.Close();
        }
        finally
        {
            foreach (var r in readers)
                r.Close();
        }
    }

    public byte[] MergeFiles(List<byte[]> sourceFiles)
    {
        if (sourceFiles == null || sourceFiles.Count == 0)
            throw new ArgumentException("At least one source PDF document is required.", nameof(sourceFiles));

        var readers = new List<PdfReader>(sourceFiles.Count);
        using MemoryStream mergeStream = new MemoryStream();
        try
        {
            PdfReader reader = new PdfReader(sourceFiles[0]);
            readers.Add(reader);
            int n = reader.NumberOfPages;

            using Document document = new Document(reader.GetPageSizeWithRotation(1));
            using PdfWriter writer = PdfWriter.GetInstance(document, mergeStream);
            writer.CloseStream = false;
            document.Open();
            PdfContentByte cb = writer.DirectContent;

            int f = 0;
            while (f < sourceFiles.Count)
            {
                for (int i = 1; i <= n; i++)
                {
                    document.SetPageSize(reader.GetPageSizeWithRotation(i));
                    document.NewPage();
                    PdfImportedPage page = writer.GetImportedPage(reader, i);
                    int rotation = reader.GetPageRotation(i);
                    if (rotation == 90 || rotation == 270)
                        cb.AddTemplate(page, 0, -1f, 1f, 0, 0, reader.GetPageSizeWithRotation(i).Height);
                    else
                        cb.AddTemplate(page, 1f, 0, 0, 1f, 0, 0);
                }
                f++;
                if (f < sourceFiles.Count)
                {
                    reader = new PdfReader(sourceFiles[f]);
                    readers.Add(reader);
                    n = reader.NumberOfPages;
                }
            }
            document.Close();
        }
        finally
        {
            foreach (var r in readers)
                r.Close();
        }

        return mergeStream.ToArray();
    }
}
