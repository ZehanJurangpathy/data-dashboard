using Data.Dashboard.Application;
using Microsoft.Data.SqlClient;

namespace Data.Dashboard.Repositories;

public sealed record SqlServerConnectionTlsOptions(bool TrustServerCertificate);

public sealed class SqlServerConnectionTester(
    SqlServerConnectionTlsOptions tlsOptions) : ISqlServerConnectionTester
{
    public async Task TestAsync(
        SqlServerConnectionSettings settings,
        CancellationToken cancellationToken)
    {
        var connectionString = SqlServerConnectionRepository.BuildConnectionString(
            settings,
            tlsOptions.TrustServerCertificate);
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
    }
}
