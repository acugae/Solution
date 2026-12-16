namespace Solution.IO;

public delegate void DelegateMessage(string Reply);
class PipeServer : IDisposable
{
    string _pipeName;
    NamedPipeServerStream? pipeServer = null;

    public void Create(string PipeName)
    {
        _pipeName = PipeName;
        var mode = OperatingSystem.IsWindows() ? PipeTransmissionMode.Message : PipeTransmissionMode.Byte;
        pipeServer = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1, mode, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
    }

    public void WriteLine(string sMessage)
    {
        try
        {
            if (pipeServer == null || !pipeServer.IsConnected)
                return;
            using StreamWriter sw = new StreamWriter(pipeServer, Encoding.UTF8, leaveOpen: true);
            sw.AutoFlush = true;
            sw.WriteLine(sMessage);
        }
        catch (Exception oEX)
        {
            Console.WriteLine(oEX.Message);
        }
    }

    public void Close(string PipeName)
    {
        Dispose();
    }

    public void Dispose()
    {
        pipeServer?.Dispose();
        pipeServer = null;
        GC.SuppressFinalize(this);
    }
}

class PipeClient : IDisposable
{
    NamedPipeClientStream? pipeStream = null;
    int iTimeout = 1000;

    public void Load(string PipeName, int TimeOut = 1000)
    {
        pipeStream = new NamedPipeClientStream(
            ".",
            PipeName,
            PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly,
            System.Security.Principal.TokenImpersonationLevel.None);
        iTimeout = TimeOut;
    }

    public string? Receive()
    {
        if (pipeStream == null)
            return null;
        try
        {
            if (!pipeStream.IsConnected)
                pipeStream.Connect(iTimeout);

            using StreamReader sr = new StreamReader(pipeStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            string? temp;
            while ((temp = sr.ReadLine()) != null)
            {
                return temp;
            }
        }
        catch (TimeoutException)
        {
            return null;
        }
        return null;
    }

    public void Dispose()
    {
        pipeStream?.Dispose();
        pipeStream = null;
        GC.SuppressFinalize(this);
    }
    //
    //private void AsyncSend(IAsyncResult iar)
    //{
    //    try
    //    {
    //        // Get the pipe
    //        NamedPipeClientStream pipeStream = (NamedPipeClientStream)iar.AsyncState;
    //        // End the write
    //        pipeStream.EndWrite(iar);
    //        pipeStream.Flush();
    //        pipeStream.Close();
    //        pipeStream.Dispose();
    //    }
    //    catch (Exception oEX)
    //    {
    //        Console.WriteLine(oEX.Message);
    //    }
    //}
}
