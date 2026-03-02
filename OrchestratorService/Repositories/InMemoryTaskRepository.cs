using System.Collections.Concurrent;
using OrchestratorService.Models;
using TaskStatus = OrchestratorService.Models.TaskStatus;

namespace OrchestratorService.Repositories;

/// <summary>
/// In-memory реализация репозитория задач индексации.
/// Использует потокобезопасный ConcurrentDictionary для хранения данных.
/// </summary>
public class InMemoryTaskRepository : IIndexingTaskRepository
{
    /// <summary>
    /// Потокобезопасное хранилище задач индексации
    /// </summary>
    private readonly ConcurrentDictionary<Guid, IndexingTask> _tasks = new();
    
    /// <inheritdoc />
    public Task<IndexingTask> GetByIdAsync(Guid id) =>
        Task.FromResult(_tasks.GetValueOrDefault(id));
    
    /// <inheritdoc />
    public Task<IEnumerable<IndexingTask>> GetByStatusAsync(TaskStatus status) =>
        Task.FromResult(_tasks.Values.Where(t => t.Status == status));
    
    /// <inheritdoc />
    public Task<IndexingTask> AddAsync(IndexingTask task)
    {
        _tasks[task.Id] = task;
        return Task.FromResult(task);
    }
    
    /// <inheritdoc />
    public Task UpdateAsync(IndexingTask task)
    {
        _tasks[task.Id] = task;
        return Task.CompletedTask;
    }
    
    /// <inheritdoc />
    public Task<bool> ExistsForSourceAsync(string sourceId) =>
        Task.FromResult(_tasks.Values.Any(t => t.SourceId == sourceId));
}
