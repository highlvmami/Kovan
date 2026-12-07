using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Kovan.Data.SqlLog;

/// <summary>Veritabanına gönderilen tek bir yazma komutu (INSERT / UPDATE / DELETE).</summary>
public record SqlLogEntry(long No, DateTime At, string Kind, string Sql);

// ===== [VERİTABANI] SqlCommandLog · EF Core'un çalıştırdığı son SQL komutlarını bellekte tutar =====
/// <summary>
/// Sunumda "Canlı Veritabanı" sayfasının sağ tarafındaki SQL günlüğü buradan gelir.
/// Uygulama boyunca tek örnek (Singleton) yaşar; son 30 komutu saklar.
/// </summary>
public class SqlCommandLog
{
    private const int Capacity = 30;
    private readonly ConcurrentQueue<SqlLogEntry> _entries = new();
    private long _counter;

    public void Add(string kind, string sql)
    {
        _entries.Enqueue(new SqlLogEntry(Interlocked.Increment(ref _counter), DateTime.Now, kind, sql));
        while (_entries.Count > Capacity && _entries.TryDequeue(out _)) { }
    }

    /// <summary>En yeni komut en üstte.</summary>
    public IReadOnlyList<SqlLogEntry> GetAll() => _entries.Reverse().ToList();

    public void Clear() => _entries.Clear();
}

// ===== [VERİTABANI] SqlLogInterceptor · EF Core'un her komutunu yakalar =====
/// <summary>
/// EF Core, veritabanına bir komut gönderdikten sonra bu sınıfın metotlarını çağırır.
/// Biz sadece veriyi değiştiren komutları (INSERT / UPDATE / DELETE) parametre
/// değerleri yerine konmuş şekilde günlüğe yazarız; böylece hocaya
/// "formda Kaydet'e bastım → veritabanına şu SQL gitti" diye gösterebiliriz.
/// </summary>
public class SqlLogInterceptor : DbCommandInterceptor
{
    private readonly SqlCommandLog _log;

    public SqlLogInterceptor(SqlCommandLog log) => _log = log;

    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        Record(command);
        return base.ReaderExecuted(command, eventData, result);
    }

    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.ReaderExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override int NonQueryExecuted(DbCommand command, CommandExecutedEventData eventData, int result)
    {
        Record(command);
        return base.NonQueryExecuted(command, eventData, result);
    }

    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Record(command);
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    private void Record(DbCommand command)
    {
        // EF Core birden fazla komutu tek seferde gönderebilir; her birini ayrı kaydet.
        // (Bölme işlemi parametreler yerine konmadan önce yapılır; açıklamadaki ';' karakteri sorun çıkarmaz.)
        foreach (var statement in command.CommandText.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var kind = statement.Split(new[] { ' ', '\n', '\r' }, 2)[0].ToUpperInvariant();
            if (kind is "INSERT" or "UPDATE" or "DELETE")
                _log.Add(kind, Inline(statement, command) + ";");
        }
    }

    /// <summary>@p0, @p1... yer tutucularının yerine gerçek değerleri koyar (sadece gösterim için).</summary>
    private static string Inline(string sql, DbCommand command)
    {
        var parameters = command.Parameters.Cast<DbParameter>()
            .OrderByDescending(p => p.ParameterName.Length);   // @p10, @p1'den önce değişsin

        foreach (var p in parameters)
        {
            var value = p.Value switch
            {
                null or DBNull => "NULL",
                string s => "'" + s.Replace("'", "''") + "'",
                DateTime d => "'" + d.ToString("yyyy-MM-dd HH:mm:ss") + "'",
                bool b => b ? "1" : "0",
                IFormattable f => f.ToString(null, System.Globalization.CultureInfo.InvariantCulture),
                var other => other.ToString() ?? "NULL"
            };
            var name = p.ParameterName.StartsWith('@') ? p.ParameterName : "@" + p.ParameterName;
            sql = sql.Replace(name, value);
        }
        return sql;
    }
}
