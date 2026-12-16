//namespace Solution.Data;
using Solution;

public class DB : IDisposable, IAsyncDisposable
{
    DataManager oData = new();
    private bool _disposed = false;
    public string connectionDefault { get; set; }
    public DB(){}

    public void Dispose()
    {
        if (!_disposed)
        {
            Close();
            for (int i = 0; i < oData.Connections.Count; i++)
            {
                try
                {
                    oData.Connections[i]?.Dispose();
                }
                catch
                {
                    // Ignore dispose errors on individual connections
                }
            }
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_disposed)
        {
            await CloseAsync().ConfigureAwait(false);
            for (int i = 0; i < oData.Connections.Count; i++)
            {
                try
                {
                    if (oData.Connections[i] != null)
                        await oData.Connections[i].DisposeAsync().ConfigureAwait(false);
                }
                catch
                {
                    // Ignore dispose errors on individual connections
                }
            }
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
    public CRUD this[string sKeyDb]
    {
        get
        {
            lock (this)
            {
                return new CRUD(this, sKeyDb);
            }
        }
    }
    public enum enModeConnectionOpen
    {
        Always, Whenever
    }
    private enModeConnectionOpen _ModeConnection = enModeConnectionOpen.Always;
    public enModeConnectionOpen ModeConnection
    {
        get { return _ModeConnection; }
        set { _ModeConnection = value; }
    }

    public DataManager DataManager
    {
        get { return oData; }
    }

    //public cCommander Commander
    //{
    //    get { return oCommander; }
    //}

    public void Open()
    {
        for (int i = 0; i < oData.Connections.Count; i++)
        {
            if (oData.Connections[i].State != ConnectionState.Open)
            {
                try
                {
                    oData.Connections[i].Open();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("DB.Open error: " + ex.Message);
                }
            }
        }
    }
    public void Close()
    {
        for (int i = 0; i < oData.Connections.Count; i++)
        {
            if (oData.Connections[i].State == ConnectionState.Open)
            {
                try
                {
                    oData.Connections[i].Close();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("DB.Close error: " + ex.Message);
                }
            }
        }
    }
    public Parameter CreateParameter(string sKey, DbType oType, ParameterDirection oParameterDirection, string sName, object oValue)
    {
        return DataManager.CreateParameter(sKey, oType, oParameterDirection, sName, oValue);
    }
    public DataTable InvokeSQL(string sSQL, params Parameter[] pParams)
    {
        return InvokeSQL(connectionDefault, sSQL, pParams.ToArray());
    }
    public DataTable InvokeSQL(string sKey, string sSQL, params Parameter[] pParams)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);
        try
        {
            if (oConn.State == ConnectionState.Closed)
                oConn.Open();
            return oData.Invoke(oConn, sSQL, pParams);
        }
        finally
        {
            if (closeConnection)
            {
                oConn.Close();
                oConn.Dispose();
            }
        }
    }
    public DataTable Invoke(string sSQL, params Parameter[] pParams)
    { 
        return Invoke(connectionDefault, sSQL, pParams.ToArray());
    }
    public DataTable Invoke(string sKey, string sSQL, params Parameter[] pParams)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);
        try
        {
            if (oConn.State == ConnectionState.Closed)
                oConn.Open();
            return oData.InvokeStore(oConn, sSQL, pParams);
        }
        finally
        {
            if (closeConnection)
            {
                oConn.Close();
                oConn.Dispose();
            }
        }
    }
    public DataTable Invoke(string sSQL)
    {
        return Invoke(connectionDefault, sSQL);
    }
    public DataTable Invoke(string sKey, string sSQL)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);
        try
        {
            if (oConn.State == ConnectionState.Closed)
                oConn.Open();
            return oData.InvokeStore(oConn, sSQL);
        }
        finally
        {
            if (closeConnection)
            {
                oConn.Close();
                oConn.Dispose();
            }
        }
    }
    public DataTable Get(string sSQL, Dictionary<string, object>? parameters = null)
    {
        return Get(connectionDefault, sSQL, parameters);
    }
    public DataTable Get(string sKey, string sSQL, Dictionary<string, object>? parameters = null)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);
        try
        {
            if (oConn.State == ConnectionState.Closed)
                oConn.Open();
            DataSet oDS = oData.GetDS(oConn, sSQL, parameters);
            if (oDS != null && oDS.Tables.Count > 0)
                return oDS.Tables[0];
            return null;
        }
        finally
        {
            if (closeConnection)
            {
                oConn.Close();
                oConn.Dispose();
            }
        }
    }
    public int Execute(string sSQL)
    {
        return Execute(connectionDefault, sSQL);
    }
    public int Execute(string sKey, string sSQL)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);
        try
        {
            if (oConn.State == ConnectionState.Closed)
                oConn.Open();
            return oData.ExecuteNonQuery(oConn, sSQL, null);
        }
        finally
        {
            if (closeConnection)
            {
                oConn.Close();
                oConn.Dispose();
            }
        }
    }

    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        for (int i = 0; i < oData.Connections.Count; i++)
        {
            if (oData.Connections[i].State != ConnectionState.Open)
            {
                try
                {
                    await oData.Connections[i].OpenAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("DB.OpenAsync error: " + ex.Message);
                }
            }
        }
    }

    public async Task CloseAsync()
    {
        for (int i = 0; i < oData.Connections.Count; i++)
        {
            if (oData.Connections[i].State == ConnectionState.Open)
            {
                try
                {
                    await oData.Connections[i].CloseAsync().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("DB.CloseAsync error: " + ex.Message);
                }
            }
        }
    }

    public Task<DataTable?> InvokeSQLAsync(string sSQL, params Parameter[] pParams)
        => InvokeSQLAsync(connectionDefault, sSQL, default, pParams);

    public async Task<DataTable?> InvokeSQLAsync(string sKey, string sSQL, CancellationToken cancellationToken = default, params Parameter[] pParams)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);

        try
        {
            if (oConn.State == ConnectionState.Closed)
                await oConn.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using Command oCMD = oData.GetCM(oConn, sSQL);
            foreach (var p in pParams)
                oCMD.Parameters.Add(p.ParameterName, p.Value ?? DBNull.Value);

            await using DbDataReader reader = await oCMD.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            return await reader.ToDataTableAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (closeConnection)
            {
                await oConn.CloseAsync().ConfigureAwait(false);
                await oConn.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public Task<DataTable?> InvokeAsync(string sSQL, params Parameter[] pParams)
        => InvokeAsync(connectionDefault, sSQL, default, pParams);

    public async Task<DataTable?> InvokeAsync(string sKey, string sSQL, CancellationToken cancellationToken = default, params Parameter[] pParams)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);

        try
        {
            if (oConn.State == ConnectionState.Closed)
                await oConn.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using Command oCMD = oData.GetCM(oConn, sSQL);
            oCMD.CommandType = CommandType.StoredProcedure;
            var addedParams = new List<(Parameter source, Parameter created)>(pParams.Length);
            foreach (var p in pParams)
            {
                Parameter oP = oData.CreateParameter(oConn, p.DbType, p.Direction, p.ParameterName, p.Value ?? DBNull.Value);
                if (p.Size > 0)
                    oP.Size = p.Size;
                oCMD.Parameters.Add(oP);
                addedParams.Add((p, oP));
            }

            DataTable? result;
            await using (DbDataReader reader = await oCMD.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false))
            {
                result = await reader.ToDataTableAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var (source, created) in addedParams)
            {
                if (source.Direction is ParameterDirection.Output or ParameterDirection.InputOutput or ParameterDirection.ReturnValue)
                    source.Value = created.Value;
            }

            return result;
        }
        finally
        {
            if (closeConnection)
            {
                await oConn.CloseAsync().ConfigureAwait(false);
                await oConn.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public Task<DataTable?> InvokeAsync(string sSQL)
        => InvokeAsync(connectionDefault, sSQL);

    public async Task<DataTable?> InvokeAsync(string sKey, string sSQL, CancellationToken cancellationToken = default)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);

        try
        {
            if (oConn.State == ConnectionState.Closed)
                await oConn.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using Command oCMD = oData.GetCM(oConn, sSQL);
            oCMD.CommandType = CommandType.StoredProcedure;

            await using DbDataReader reader = await oCMD.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            return await reader.ToDataTableAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (closeConnection)
            {
                await oConn.CloseAsync().ConfigureAwait(false);
                await oConn.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public Task<DataTable?> GetAsync(string sSQL, Dictionary<string, object>? parameters = null, CancellationToken cancellationToken = default)
        => GetAsync(connectionDefault, sSQL, parameters, cancellationToken);

    public async Task<DataTable?> GetAsync(string sKey, string sSQL, Dictionary<string, object>? parameters = null, CancellationToken cancellationToken = default)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);

        try
        {
            if (oConn.State == ConnectionState.Closed)
                await oConn.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using Command oCMD = oData.GetCM(oConn, sSQL, parameters);
            await using DbDataReader reader = await oCMD.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            return await reader.ToDataTableAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (closeConnection)
            {
                await oConn.CloseAsync().ConfigureAwait(false);
                await oConn.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    public Task<int> ExecuteAsync(string sSQL, Dictionary<string, object>? parameters = null, CancellationToken cancellationToken = default)
        => ExecuteAsync(connectionDefault, sSQL, parameters, cancellationToken);

    public async Task<int> ExecuteAsync(string sKey, string sSQL, Dictionary<string, object>? parameters = null, CancellationToken cancellationToken = default)
    {
        bool closeConnection = _ModeConnection == enModeConnectionOpen.Whenever;
        Connection oConn = (closeConnection ? oData.Connections.Clone(sKey) : oData.Connections[sKey]);

        try
        {
            if (oConn.State == ConnectionState.Closed)
                await oConn.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using Command oCMD = oData.GetCM(oConn, sSQL, parameters);
            return await oCMD.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            if (closeConnection)
            {
                await oConn.CloseAsync().ConfigureAwait(false);
                await oConn.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}


