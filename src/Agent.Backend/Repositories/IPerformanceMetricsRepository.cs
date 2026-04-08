using System.Data;
using Agent.Backend.Models;

namespace Agent.Backend.Repositories;

/// <summary>
/// Interface for PerformanceMetrics repository.
/// </summary>
public interface IPerformanceMetricsRepository
{
    Task<int> CreateAsync(PerformanceMetric metric);
    Task<PerformanceMetric?> GetByIdAsync(int id);
    Task<IEnumerable<PerformanceMetric>> GetByProposalIdAsync(int proposalId);
    Task<PerformanceMetric?> GetBaselineAsync(int proposalId);
    Task<PerformanceMetric?> GetCurrentAsync(int proposalId);
    Task<PerformanceComparison?> GetComparisonAsync(int proposalId);
}
