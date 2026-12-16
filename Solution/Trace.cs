namespace Solution;

//public enum enCategory { Off, Error, Warning, Info, Verbose };
/// <summary>
/// Classe per la gestione del trace.
/// </summary>
public class Trace
{
    static int iLevel = 0;
    static bool bIsSuspend = false;
    static string[] osLevel = new string[] { "Off", "Error", "Warning", "Info", "Verbose" };
    static bool bPrintDateTime = false;
    static string sFormatDateTime = "yyyy-MM-dd HH:mm:ss";
    /// <summary>
    /// Inizializza una nuova istanza della classe.
    /// </summary>
    public Trace()
    {
        System.Diagnostics.Trace.AutoFlush = true;
    }
    /// <summary>
    /// Imposta se la data deve essere scritta.
    /// </summary>
    public static bool PrintDateTime
    {
        get { return bPrintDateTime; }
        set { bPrintDateTime = value; }
    }
    /// <summary>
    /// Imposta il formato della data scritta.
    /// </summary>
    public static string FormatDateTime
    {
        get { return sFormatDateTime; }
        set { sFormatDateTime = value; }
    }

    /// <summary>
    /// Imposta se la data deve essere sospesa, quindi non scritta fino all'annullamento della sospensione.
    /// </summary>
    public static bool IsSuspend
    {
        get { return bIsSuspend; }
        set { bIsSuspend = value; }
    }

    /// <summary>
    /// Imposta i nomi dei livelli in un array.
    /// </summary>
    public static string[] StringLevel
    {
        get { return osLevel; }
        set { osLevel = value; }
    }

    /// <summary>
    /// Definisce l'indice dei livelli contenuti nell'array.
    /// </summary>
    public static int Level
    {
        get { return iLevel; }
        set { iLevel = value; }
    }
    /// <summary>
    /// Aggiunge nuovi Listener all'istanza.
    /// </summary>
    public static void AddListener(TraceListener oTL)
    {
        System.Diagnostics.Trace.Listeners.Add(oTL);
    }
    /// <summary>
    /// Elimina nuovi Listener all'istanza.
    /// </summary>
    public static void DelListener(TraceListener oTL)
    {
        System.Diagnostics.Trace.Listeners.Remove(oTL);
    }

    /// <summary>
    /// Scrive un testo specficato se la condizione � True.
    /// </summary>
    public static void WriteLine(bool condition, string sMessage)
    {
        if (bIsSuspend)
            return;
        System.Diagnostics.Trace.WriteLineIf(condition, print(sMessage));
        System.Diagnostics.Trace.Flush();
    }
    /// <summary>
    /// Scrive un testo specficato.
    /// </summary>
    public static void WriteLine(string sMessage)
    {
        if (bIsSuspend)
            return;
        System.Diagnostics.Trace.WriteLine(print(sMessage));
        System.Diagnostics.Trace.Flush();
    }

    /// <summary>
    /// Scrive il testo specficato nella categoria specificata.
    /// </summary>
    public static void WriteLine(string sMessage, string category)
    {
        if (bIsSuspend)
            return;
        System.Diagnostics.Trace.WriteLine(print(sMessage), category);
        System.Diagnostics.Trace.Flush();
    }
    /// <summary>
    /// Scrive il testo specficato se il Livello � inferiore a quello scelto.
    /// </summary>
    public static void WriteLine(string sMessage, TraceLevel oTraceLevel)
    {
        if (bIsSuspend)
            return;
        int intLevel = 0;
        if (oTraceLevel == TraceLevel.Error)
            intLevel = 1;
        if (oTraceLevel == TraceLevel.Warning)
            intLevel = 2;
        if (oTraceLevel == TraceLevel.Info)
            intLevel = 3;
        if (oTraceLevel == TraceLevel.Verbose)
            intLevel = 4;
        WriteLine(sMessage, intLevel);
    }
    /// <summary>
    /// Scrive il testo specficato se il Livello � inferiore a quello scelto.
    /// </summary>
    public static void WriteLine(string sMessage, int intLevel)
    {
        if (bIsSuspend)
            return;
        if (intLevel <= iLevel)
        {
            var levels = Volatile.Read(ref osLevel);
            string category = levels != null && intLevel >= 0 && intLevel < levels.Length ? levels[intLevel] : "Unknown";
            System.Diagnostics.Trace.WriteLine(print(sMessage), category);
            System.Diagnostics.Trace.Flush();
        }
    }
    /// <summary>
    /// Scrive il testo specficato se la condizione � True e il Livello � inferiore a quello scelto.
    /// </summary>
    public static void WriteLine(bool condition, string sMessage, int intLevel)
    {
        if (bIsSuspend)
            return;
        if (intLevel <= iLevel)
        {
            var levels = Volatile.Read(ref osLevel);
            string category = levels != null && intLevel >= 0 && intLevel < levels.Length ? levels[intLevel] : "Unknown";
            System.Diagnostics.Trace.WriteLineIf(condition, print(sMessage), category);
            System.Diagnostics.Trace.Flush();
        }
    }

    private static string print(string sMessage)
    {
        string sResult = "";
        try
        {
            if (bPrintDateTime)
                sResult += DateTime.Now.ToString(sFormatDateTime) + " ";
            string sanitized = string.IsNullOrEmpty(sMessage) ? string.Empty : sMessage.Replace("\r", "\\r").Replace("\n", "\\n");
            sResult += sanitized;
            return sResult;
        }
        catch (Exception ex)
        {
            return "Error : " + ex.Message;
        }
    }
}
