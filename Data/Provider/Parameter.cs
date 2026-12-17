namespace Solution.Data.Provider;

/// <summary>
/// Classe per la gestione del parametro in un command.
/// </summary>
public class Parameter
{
    private DbParameter parameter;
    private int _size;
    /// <summary>
    /// 
    /// </summary>
    /// <param name="oCn"></param>
    public Parameter(Connection oCn)
    {
        parameter = oCn.Provider.CreateDataParameter();
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="oCn"></param>
    public Parameter(Connection oCn, System.Data.DbType oDbType, System.Data.ParameterDirection oDirection, string sName, object oValue)
    {
        parameter = oCn.Provider.CreateDataParameter();
        this.DbType = oDbType;
        this.Direction = oDirection;
        this.ParameterName = sName;
        this.Value = oValue;
    }

    public Parameter(Connection oCn, System.Data.DbType oDbType, System.Data.ParameterDirection oDirection, string sName, object oValue, bool isNullable)
    {
        parameter = oCn.Provider.CreateDataParameter();
        this.DbType = oDbType;
        this.Direction = oDirection;
        this.ParameterName = sName;
        this.Value = oValue;
        this.IsNullable = isNullable;
    }

    /// <summary>
    /// 
    /// </summary>
    public System.Data.DbType DbType
    {
        get { return parameter.DbType; }
        set { parameter.DbType = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public System.Data.ParameterDirection Direction
    {
        get { return parameter.Direction; }
        set { parameter.Direction = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public bool IsNullable
    {
        get { return parameter.IsNullable; }
        set { parameter.IsNullable = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public int Size
    {
        get { return parameter.Size; }
        set { _size = value; parameter.Size = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public string ParameterName
    {
        get { return parameter.ParameterName; }
        set { parameter.ParameterName = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public string SourceColumn
    {
        get { return parameter.SourceColumn; }
        set { parameter.SourceColumn = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public System.Data.DataRowVersion SourceVersion
    {
        get { return parameter.SourceVersion; }
        set { parameter.SourceVersion = value; }
    }
    /// <summary>
    /// 
    /// </summary>
    public object Value
    {
        get { return parameter.Value; }
        set { parameter.Value = NormalizeValue(value); }
    }

    private static object? NormalizeValue(object? value)
    {
        if (value is null || value is DBNull)
            return value;

        if (value is Newtonsoft.Json.Linq.JValue jValue)
        {
            object? inner = jValue.Value;
            if (inner is null)
                return DBNull.Value;
            if (inner is Uri uri)
                return uri.ToString();
            return inner;
        }

        if (value is Newtonsoft.Json.Linq.JToken jToken)
        {
            return jToken.Type == Newtonsoft.Json.Linq.JTokenType.Null || jToken.Type == Newtonsoft.Json.Linq.JTokenType.Undefined
                ? DBNull.Value
                : jToken.ToString(Newtonsoft.Json.Formatting.None);
        }

        if (value is System.Text.Json.JsonElement jsonElement)
        {
            return jsonElement.ValueKind switch
            {
                System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined => DBNull.Value,
                System.Text.Json.JsonValueKind.String => (object?)jsonElement.GetString() ?? DBNull.Value,
                System.Text.Json.JsonValueKind.True => true,
                System.Text.Json.JsonValueKind.False => false,
                System.Text.Json.JsonValueKind.Number => jsonElement.TryGetInt64(out long l)
                    ? l
                    : jsonElement.TryGetDecimal(out decimal d)
                        ? d
                        : jsonElement.GetDouble(),
                _ => jsonElement.GetRawText()
            };
        }

        if (value is Uri rawUri)
            return rawUri.ToString();

        return value;
    }
    /// <summary>
    /// 
    /// </summary>
    public DbParameter DbParameter
    {
        get { return parameter; }
        set { parameter = value; }
    }
}
