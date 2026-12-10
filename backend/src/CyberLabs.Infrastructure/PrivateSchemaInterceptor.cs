using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace CyberLabs.Infrastructure;

// نضبط المخطط بعد فتح كل اتصال منطقي، حتى عند إعادة استعمال pool.
// لا نعتمد تمرير search_path في startup packet عبر وسيط Supabase.
public sealed class PrivateSchemaInterceptor:DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection,ConnectionEndEventData eventData)
    {
        using var command=connection.CreateCommand();command.CommandText="SET search_path TO cyberlabs";command.ExecuteNonQuery();
    }
    public override async Task ConnectionOpenedAsync(DbConnection connection,ConnectionEndEventData eventData,CancellationToken cancellationToken=default)
    {
        await using var command=connection.CreateCommand();command.CommandText="SET search_path TO cyberlabs";await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
