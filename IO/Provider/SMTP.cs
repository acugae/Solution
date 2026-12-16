namespace Solution.IO.Provider;
public interface IMailsProvider
{
    void SetConfig(Dictionary<String, String> parameters, DB _oDB, XML _oXML = null);
    void AddToQueue(DataRow data);
    void Run();
    void Close();
}
public class SMTP : IMailsProvider
{
    string host = string.Empty;
    public bool EnableSsl { get; set; } = true;

    private static string SanitizeHeader(string? value)
        => string.IsNullOrEmpty(value) ? string.Empty : value.Replace("\r", string.Empty).Replace("\n", string.Empty);

    private static string? GetOptionalColumn(DataRow row, string columnName)
        => row.Table.Columns.Contains(columnName) && row[columnName] != DBNull.Value
            ? row[columnName]?.ToString()
            : null;

    public void AddToQueue(DataRow row)
    {
        string sFrom = SanitizeHeader(GetOptionalColumn(row, "ml_from"));
        string sTo = SanitizeHeader(GetOptionalColumn(row, "ml_to"));
        string? sCC = GetOptionalColumn(row, "ml_cc");
        string Subject = SanitizeHeader(GetOptionalColumn(row, "ml_subject"));
        string sBody = GetOptionalColumn(row, "ml_body") ?? string.Empty;
        string? sFile = GetOptionalColumn(row, "ml_file");
        bool isHtml = row.Table.Columns.Contains("ml_isHtml") && row["ml_isHtml"] != DBNull.Value && Convert.ToBoolean(row["ml_isHtml"]);
        string? sBcc = GetOptionalColumn(row, "ml_bcc");

        using MailMessage MyMessage = new MailMessage();
        MyMessage.From = new MailAddress(sFrom);

        string[] sVTo = sTo.Replace(";", ",").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string recipient in sVTo)
            MyMessage.To.Add(SanitizeHeader(recipient));

        if (!string.IsNullOrWhiteSpace(sCC))
        {
            foreach (string recipient in sCC.Replace(";", ",").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                MyMessage.CC.Add(SanitizeHeader(recipient));
        }

        if (!string.IsNullOrWhiteSpace(sBcc))
        {
            foreach (string recipient in sBcc.Replace(";", ",").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                MyMessage.Bcc.Add(SanitizeHeader(recipient));
        }

        MyMessage.Subject = Subject;
        MyMessage.IsBodyHtml = isHtml;
        MyMessage.Body = sBody;
        if (isHtml)
            MyMessage.BodyEncoding = Encoding.UTF8;

        if (!string.IsNullOrWhiteSpace(sFile))
        {
            FileManager.ValidatePath(sFile);
            MyMessage.Attachments.Add(new Attachment(sFile));
        }

        using SmtpClient emailClient = new SmtpClient(host) { EnableSsl = EnableSsl };
        emailClient.Send(MyMessage);
    }

    public void Run()
    {
    }

    public void SetConfig(Dictionary<string, string> parameters, DB _oDB, XML _oXML = null)
    {
        host = parameters.FirstOrDefault(x => x.Key == "host").Value ?? string.Empty;
        if (parameters.TryGetValue("enableSsl", out var sslVal) && bool.TryParse(sslVal, out var ssl))
            EnableSsl = ssl;
    }

    void IMailsProvider.Close()
    {
        Close();
    }

    private void Close()
    {
    }
}
