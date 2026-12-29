using Data.Dashboard.Application;
using Microsoft.Data.SqlClient;

namespace Data.Dashboard.Repositories;

public sealed class SqlServerConnectionTester : ISqlServerConnectionTester
{
    public async Task TestAsync(
        SqlServerConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connectionString = SqlServerConnectionRepository.BuildConnectionString(settings);
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
    }
}
