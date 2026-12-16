using Newtonsoft.Json.Linq;
using NPOI.XWPF.UserModel;
using Solution.Data;
using System.Dynamic;
using System.Web;
using static iTextSharp.text.pdf.AcroFields;

namespace Solution;

public static class HttpContextExtensions
{
    public static async Task<string> GetBody(this HttpRequest oRequest)
    {
        try
        {
            return await oRequest.Body.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            return JsonConvert.SerializeObject(new { errormessage = ex.Message });
        }
    }
}
public static class ExpandoObjectMethods
{
    public static T FirstOrDefault<T>(this ExpandoObject oExpandoObject, string key)
    {
        object r = oExpandoObject.FirstOrDefault(x => x.Key == key).Value;
        return (r is T) ? (T)r : default(T);
    }
}
public static class DataTableExtensions
{
    public static List<Dictionary<string, object>> ToKeyValue(this DataTable dt)
    {
        List<Dictionary<string, object>> oResult = new List<Dictionary<string, object>>();
        foreach (DataRow row in dt.Rows)
            oResult.Add(row.ToDictionary());
        return oResult;
    }

    public static List<dynamic> ToDynamic(this DataTable dt)
    {
        List<dynamic> oResult = new List<dynamic>();
        foreach (DataRow row in dt.Rows)
            oResult.Add(row.ToDynamic());
        return oResult;
    }
    public static List<ExpandoObject> ToExpando(this DataTable dt)
    {
        List<ExpandoObject> oResult = new List<ExpandoObject>();
        foreach (DataRow row in dt.Rows)
            oResult.Add(row.ToExpando());
        return oResult;
    }
    public static List<K> To<K>(this DataTable dt, Maps maps = null) where K : new()
    {
        List<K> oResult = new List<K>();
        foreach (DataRow row in dt.Rows)
            oResult.Add(row.To<K>(maps));
        return oResult;
    }
    public static CRUDBase[] ToCrud(this DataTable dataTable)
    {
        List<CRUDBase> oResult = new List<CRUDBase>();
        for (int i = 0; dataTable != null && i < dataTable.Rows.Count; i++)
        {
            DataRow oDR = dataTable.Rows[i];
            CRUDBase oCB = new CRUDBase(dataTable.TableName);
            oCB.Attributes = dataTable.Columns.Cast<DataColumn>().ToDictionary(column => column.ColumnName, column => oDR[column]);
            oResult.Add(oCB);
        }
        return oResult.ToArray();
    }
    public static Dictionary<string, object> ToKeyValueByColumns(this DataTable dt, string columnNameKey, string columnNameValue)
    {
        if (dt is null || !dt.Columns.Contains(columnNameKey) || !dt.Columns.Contains(columnNameValue))
            throw new Exception("ToKeyValueByColumns, column name not found.");

        Dictionary<string, object> oResult = new Dictionary<string, object>();
        foreach (DataRow row in dt.Rows)
        {
            object value = row[columnNameValue];
            if (row[columnNameValue] == DBNull.Value)
                value = null;
            oResult[row[columnNameKey].ToString()] = value;
        }
        return oResult;
    }

}


public static class DataRowExtensions
{
    // Overload 1: Se non passi un fallback, usa la colonna se disponibile, altrimenti default(T)
    public static T GetValueOrDefault<T>(this DataRow row, string columnName)
    {
        if (!row.IsNull(columnName))
        {
            return ConvertValue<T>(row[columnName]);
        }

        var column = row.Table.Columns[columnName];
        if (column != null && column.DefaultValue != DBNull.Value)
        {
            return ConvertValue<T>(column.DefaultValue);
        }

        return default;
    }

    // Overload 2: Se passi un fallback esplicito, questo ha la priorità sul default di colonna
    public static T GetValueOrDefault<T>(this DataRow row, string columnName, T fallbackValue)
    {
        if (!row.IsNull(columnName))
        {
            return ConvertValue<T>(row[columnName]);
        }

        return fallbackValue;
    }

    private static T ConvertValue<T>(object value)
    {
        Type targetType = typeof(T);
        Type underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        return (T)Convert.ChangeType(value, underlyingType);
    }

    public static Dictionary<string, object> ToDictionary(this DataRow dr)
    {
        if (dr == null)
            return [];
        Dictionary<string, object> oResult = new Dictionary<string, object>();
        foreach (DataColumn column in dr.Table.Columns)
            oResult[column.ColumnName] = (Convert.IsDBNull(dr[column]) ? null : dr[column]);
        return oResult;
    }
    public static List<KeyValuePair<string, object>> ToKeyValue(this DataRow dr)
    {
        if (dr == null)
            return [];
        var keyValuePairs = new List<KeyValuePair<string, object>>();
        foreach (DataColumn column in dr.Table.Columns)
            keyValuePairs.Add(new KeyValuePair<string, object>(column.ColumnName, (Convert.IsDBNull(dr[column]) ? null : dr[column])));
        return keyValuePairs;
    }
    public static dynamic ToDynamic(this DataRow dr)
    {
        return dr.ToDictionary().ToDynamic();
    }
    public static ExpandoObject ToExpando(this DataRow dr)
    {
        return dr.ToDictionary().ToExpando();
    }
    /// <summary>
    /// Converet un DataRow in un oggetto prestabilito.
    /// </summary>
    /// <typeparam name="T">Tipo di destinazione</typeparam>
    /// <param name="row"></param>
    /// <param name="maps"></param>
    /// <returns></returns>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, PropertyInfo[]> _typePropertiesCache = new();

    public static T To<T>(this DataRow row, Maps maps = null) where T : new()
    {
        PropertyInfo[] Properties = _typePropertiesCache.GetOrAdd(typeof(T), static t => t.GetProperties());
        T obj = new();

        if (maps is null)
        {
            maps = new();
            foreach (PropertyInfo objProperty in Properties)
            {
                if (!row.Table.Columns.Contains(objProperty.Name))
                    continue;
                maps.Add(objProperty.Name, objProperty.Name);
            }
        }

        try
        {
            foreach (PropertyInfo objProperty in Properties)
            {
                if (!objProperty.CanWrite || !maps.Targets.ContainsKey(objProperty.Name))
                    continue;
                string sourceName = maps.Targets[objProperty.Name].Source;
                object? value = row[sourceName];
                if (value is null || value == DBNull.Value)
                    continue;

                string? valueStr = value.ToString();
                if (!string.IsNullOrEmpty(valueStr))
                {
                    Type targetType = Nullable.GetUnderlyingType(objProperty.PropertyType) ?? objProperty.PropertyType;
                    object? converted;
                    if (targetType.IsInstanceOfType(value))
                        converted = value;
                    else if (targetType.IsEnum)
                        converted = value is string s ? Enum.Parse(targetType, s, ignoreCase: true) : Enum.ToObject(targetType, value);
                    else if (targetType == typeof(Guid))
                        converted = value is Guid g ? g : Guid.Parse(valueStr);
                    else
                        converted = Convert.ChangeType(value, targetType);

                    objProperty.SetValue(obj, converted, null);
                }
            }
            return obj;
        }
        catch
        {
            return obj;
        }
    }

}
public static class DictionaryStringObjectExtensions
{
    public static dynamic ToDynamic(this Dictionary<string, object> dict)
    {
        var response = new ExpandoObject();
        var eoColl = (ICollection<KeyValuePair<string, object>>)response;
        foreach (var kvp in dict)
        {
            eoColl.Add(kvp);
        }
        return response;
    }
    public static ExpandoObject ToExpando(this Dictionary<string, object> dict)
    {
        var response = new ExpandoObject();
        var eoColl = (ICollection<KeyValuePair<string, object>>)response;
        foreach (var kvp in dict)
        {
            eoColl.Add(kvp);
        }
        return response;
    }
}
public static class DictionaryExtensions
{
    public static Dictionary<TKey, TValue> Set<TKey, TValue>(this Dictionary<TKey, TValue> dict, TKey key, TValue value)
    {
        dict[key] = value;
        return dict;
    }
}
public static class RequestExtensions
{
    public static async Task<string> ReadAsStringAsync(this Stream requestBody, bool leaveOpen = false)
    {
        using StreamReader reader = new(requestBody, leaveOpen: leaveOpen);
        var bodyAsString = await reader.ReadToEndAsync();
        return bodyAsString;
    }
}

public static class StringExtensions
{
    public static T Deserialize<T>(this string _string) { return JsonConvert.DeserializeObject<T>(_string); }
    public static T Deserialize<T>(string sJson, JsonSerializerSettings oSetting) { return JsonConvert.DeserializeObject<T>(sJson, oSetting); }
    public static T Deserialize<T>(string sJson, params JsonConverter[] converter) { return JsonConvert.DeserializeObject<T>(sJson, converter); }
    public static string[] GetIntoTag(this string _string, string sTagBegin, string sTagEnd)
    {
        List<string> vString = new List<string>();
        Tuple<string?, int> item = new(null, 0);
        for (; item.Item2 != -1;)
        {
            item = _string.GetIntoTag(sTagBegin, sTagEnd, item.Item2);
            if (item.Item1 != null && item.Item2 != -1)
                vString.Add(item.Item1);
        }
        return vString.ToArray();
    }

    private static Tuple<string, int> GetIntoTag(this string _string, string sTagBegin, string sTagEnd, int index)
    {
        int iBBody = _string.IndexOf(sTagBegin, index);
        if (iBBody != -1)
        {
            int iEBody = _string.IndexOf(sTagEnd, iBBody + sTagBegin.Length + 1);
            if (iEBody != -1)
            {
                index = iEBody + 1;
                return new Tuple<string, int>(_string.Substring(iBBody + sTagBegin.Length, iEBody - (iBBody + sTagBegin.Length)), index);
            }
        }
        index = -1;
        return new Tuple<string,int>(_string, index);
    }
    public static bool IsNumber(this string _string)
    {
        return int.TryParse(_string, out _);
    }
    public static Dictionary<string, string> ToDictionary(this string _string, string pairSeparator, string keyValueSeparator)
    {
        var result = new Dictionary<string, string>();

        // Verifica che la stringa non sia nulla o vuota
        if (string.IsNullOrEmpty(_string))
            return result;

        foreach (var pair in _string.Split(pairSeparator))
        {
            var keyValue = pair.Split(keyValueSeparator);
            if (keyValue.Length == 2)
            {
                string key = keyValue[0].Trim();
                string value = keyValue[1].Trim();
                result[key] = value;
            }
        }

        return result;
    }
    public static TEnum ParseEnum<TEnum>(this string value, TEnum defaultValue = default, bool ignoreCase = false) where TEnum : struct, Enum
    {
        // Parsing case insensitive con valore di default in caso di errore
        return Enum.TryParse(value, ignoreCase, out TEnum parsedValue) && Enum.IsDefined(typeof(TEnum), parsedValue)
            ? parsedValue
            : defaultValue;
    }
}

public static class ObjectExtensions
{
    public static string Serialize(this object obj, JsonSerializerSettings? oSetting = null)
    {
        return JsonConvert.SerializeObject(obj, Newtonsoft.Json.Formatting.Indented, oSetting);
    }
}

public static class DbDataReaderExtensions
{
    public static async Task<DataTable> ToDataTableAsync(this DbDataReader reader, CancellationToken ct = default)
    {
        var dt = new DataTable();

        for (int i = 0; i < reader.FieldCount; i++)
            dt.Columns.Add(reader.GetName(i), reader.GetFieldType(i));

        while (await reader.ReadAsync(ct))
        {
            var row = dt.NewRow();
            for (int i = 0; i < reader.FieldCount; i++)
                row[i] = reader.IsDBNull(i) ? DBNull.Value : reader.GetValue(i);
            dt.Rows.Add(row);
        }

        return dt;
    }
}