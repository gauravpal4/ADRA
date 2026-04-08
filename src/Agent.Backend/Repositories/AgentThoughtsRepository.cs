using System.Data;
using Dapper;
using Agent.Backend.Models;
using Microsoft.Data.SqlClient;

namespace Agent.Backend.Repositories;

/// <summary>
/// Repository for AgentThoughts using Dapper.
/// </summary>
public class AgentThoughtsRepository : IAgentThoughtsRepository
{
    private readonly string _connectionString;

    public AgentThoughtsRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public async Task<long> CreateAsync(AgentThought thought)
    {
        const string sql = @"
            INSERT INTO AgentThoughts (
                ProposalId, AgentName, ThoughtType, Content, Metadata, Timestamp
            )
            OUTPUT INSERTED.Id
            VALUES (
                @ProposalId, @AgentName, @ThoughtType, @Content, @Metadata, @Timestamp
            )";

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteScalarAsync<long>(sql, thought);
    }

    public async Task<AgentThought?> GetByIdAsync(long id)
    {
        const string sql = @"
            SELECT * FROM AgentThoughts 
            WHERE Id = @Id";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<AgentThought>(sql, new { Id = id });
    }

    public async Task<IEnumerable<AgentThought>> GetByProposalIdAsync(int proposalId)
    {
        const string sql = @"
            SELECT * FROM AgentThoughts 
            WHERE ProposalId = @ProposalId 
            ORDER BY Timestamp ASC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<AgentThought>(sql, new { ProposalId = proposalId });
    }

    public async Task<IEnumerable<AgentThought>> GetRecentAsync(int limit = 100)
    {
        const string sql = @"
            SELECT TOP (@Limit) * FROM AgentThoughts 
            ORDER BY Timestamp DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<AgentThought>(sql, new { Limit = limit });
    }

    public async Task<IEnumerable<AgentThought>> GetByAgentNameAsync(string agentName, int limit = 50)
    {
        const string sql = @"
            SELECT TOP (@Limit) * FROM AgentThoughts 
            WHERE AgentName = @AgentName 
            ORDER BY Timestamp DESC";

        using var connection = new SqlConnection(_connectionString);
        return await connection.QueryAsync<AgentThought>(sql, new { AgentName = agentName, Limit = limit });
    }

    public async Task<int> DeleteOlderThanAsync(DateTime cutoffDate)
    {
        const string sql = @"
            DELETE FROM AgentThoughts 
            WHERE Timestamp < @CutoffDate";

        using var connection = new SqlConnection(_connectionString);
        return await connection.ExecuteAsync(sql, new { CutoffDate = cutoffDate });
    }
}
