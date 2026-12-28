using System.Data;
using Microsoft.Data.SqlClient;

namespace PulseWatch.Infrastructure.Persistence;

internal sealed class SqlAmbientState
{
    public required SqlConnection Connection { get; init; }
    public required IDbTransaction Transaction { get; init; }
}

internal static class SqlAmbientContext
{
    private static readonly AsyncLocal<SqlAmbientState?> CurrentState = new();

    public static SqlAmbientState? Current
    {
        get => CurrentState.Value;
        set => CurrentState.Value = value;
    }
}
