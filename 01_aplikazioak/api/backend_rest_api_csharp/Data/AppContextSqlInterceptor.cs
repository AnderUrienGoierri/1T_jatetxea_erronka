using System.Text.RegularExpressions;
using NHibernate;
using NHibernate.SqlCommand;

namespace Jatetxea.Api.Data;

/// <summary>
/// Uneko HTTP eskaeraren aplikazio-izena (X-App-Name) gordetzen du (AsyncLocal)
/// eta NHibernate-k MySQL-era bidaltzen dituen SQL kontsulten hasieran
/// /* app=TPV */ moduko iruzkin bat txertatzen du.
/// </summary>
public static class AppRequestContext
{
    private static readonly AsyncLocal<string?> _currentApp = new();
    private static readonly Regex SafeNameRegex = new(@"[^A-Za-z0-9_\-]", RegexOptions.Compiled);

    public static string? CurrentApp
    {
        get => _currentApp.Value;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _currentApp.Value = null;
                return;
            }
            var clean = SafeNameRegex.Replace(value.Trim(), string.Empty);
            _currentApp.Value = clean.Length > 24 ? clean[..24] : (clean.Length > 0 ? clean : null);
        }
    }
}

public sealed class AppContextSqlInterceptor : EmptyInterceptor
{
    public override SqlString OnPrepareStatement(SqlString sql)
    {
        var app = AppRequestContext.CurrentApp;
        if (string.IsNullOrEmpty(app))
            return sql;

        return new SqlString($"/* app={app} */ ").Append(sql);
    }
}
