using OrchestratorService.Clients;
using OrchestratorService.Dtos;
using OrchestratorService.Models;
using OrchestratorService.Repositories;
using OrchestratorService.BackgroundServices;
using TaskStatus = OrchestratorService.Models.TaskStatus;

namespace OrchestratorService.Services;

/// <summary>
/// Реализация сервиса оркестрации с поддержкой фоновых задач и очередей
/// </summary>
public class OrchestratorService : IOrchestratorService
{
    private readonly IIndexingTaskRepository _repository;
    private readonly ISearchEngineClient _searchEngineClient;
    private readonly ILogger<OrchestratorService> _logger;
    private readonly IBackgroundTaskQueue _taskQueue;

    public OrchestratorService(
        IIndexingTaskRepository repository,
        ISearchEngineClient searchEngineClient,
        ILogger<OrchestratorService> logger,
        IBackgroundTaskQueue taskQueue)
    {
        _repository = repository;
        _searchEngineClient = searchEngineClient;
        _logger = logger;
        _taskQueue = taskQueue;
    }

    /// <inheritdoc />
    public async Task<IndexingTask> StartIndexingAsync(string sourceId, string sourcePath)
    {
        _logger.LogInformation("Запуск индексации источника {SourceId} пути {SourcePath}", sourceId, sourcePath);
        
        if (await _repository.ExistsForSourceAsync(sourceId))
        {
            _logger.LogWarning("Индексация уже запущена для источника {SourceId}", sourceId);
            throw new InvalidOperationException($"Индексация уже запущена для источника {sourceId}");
        }

        var task = new IndexingTask
        {
            Id = Guid.NewGuid(),
            SourceId = sourceId,
            SourcePath = sourcePath,
            Status = TaskStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            RetryCount = 0
        };

        await _repository.AddAsync(task);
        _logger.LogInformation("Создана задача индексации {TaskId} источника {SourceId}", task.Id, sourceId);

        await _taskQueue.QueueBackgroundWorkItemAsync(async (cancellationToken) =>
        {
            await ProcessIndexingTaskAsync(task.Id, cancellationToken);
        });

        return task;
    }

    /// <summary>
    /// Обрабатывает задачу индексации в фоновом режиме
    /// </summary>
    /// <param name="taskId">Идентификатор задачи</param>
    /// <param name="cancellationToken">Токен отмены</param>
    private async Task ProcessIndexingTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var task = await _repository.GetByIdAsync(taskId);
        if (task == null) return;

        try
        {
            task.Status = TaskStatus.Processing;
            task.StartedAt = DateTime.UtcNow;
            await _repository.UpdateAsync(task);

            _logger.LogInformation("Отправка задачи индексации {TaskId}", taskId);
            
            var result = await _searchEngineClient.SubmitIndexingJobAsync(task.SourcePath, cancellationToken);
            
            task.Metadata = new Dictionary<string, object>
            {
                ["externalJobId"] = result.JobId,
                ["estimatedTimeSeconds"] = result.EstimatedTimeSeconds
            };
            
            task.Status = TaskStatus.Completed;
            task.CompletedAt = DateTime.UtcNow;
            
            _logger.LogInformation("Задача успешно проиндексирована {TaskId}", taskId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка во время выполнения индексации задачи {TaskId}", taskId);
            
            task.Status = TaskStatus.Failed;
            task.ErrorMessage = ex.Message;
            
            if (task.RetryCount < 3 && !IsPermanentFailure(ex))
            {
                task.RetryCount++;
                task.Status = TaskStatus.Pending;
                _logger.LogInformation("Планирование новой попытки {RetryCount} для задачи {TaskId}", task.RetryCount, taskId);
                
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, task.RetryCount)), cancellationToken);
                await _taskQueue.QueueBackgroundWorkItemAsync(async (ct) =>
                {
                    await ProcessIndexingTaskAsync(taskId, ct);
                });
            }
        }
        finally
        {
            await _repository.UpdateAsync(task);
        }
    }

    /// <summary>
    /// Определяет, является ли ошибка постоянной (не подлежит повторным попыткам)
    /// </summary>
    /// <param name="ex">Исключение для анализа</param>
    /// <returns>true если ошибка постоянная</returns>
    private bool IsPermanentFailure(Exception ex)
    {
        return ex is InvalidOperationException || 
                ex is ArgumentException ||
                ex is UnauthorizedAccessException;
    }

    /// <inheritdoc />
    public async Task<IndexingTask> GetTaskStatusAsync(Guid taskId)
    {
        _logger.LogDebug("Получение статуса задачи {TaskId}", taskId);
        return await _repository.GetByIdAsync(taskId);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<IndexingTask>> GetActiveTasksAsync()
    {
        _logger.LogDebug("Получение всех активных задач");
        return await _repository.GetByStatusAsync(TaskStatus.Processing);
    }

    /// <inheritdoc />
    public async Task<SearchResponseDto> SearchAsync(string query, int limit = 10)
    {
        var correlationId = Guid.NewGuid().ToString();
        using var _ = _logger.BeginScope(new Dictionary<string, object>
        {
            ["CorrelationId"] = correlationId,
            ["Query"] = query
        });

        _logger.LogInformation("Выполнение поискового запроса");
        
        try
        {
            var result = await _searchEngineClient.SearchAsync(query, limit, CancellationToken.None);
            _logger.LogInformation("Запрос завершён с количеством результатов {Count} в течение времени {TimeMs}ms", 
                result.Results.Count, result.QueryTimeMs);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка во время выполнения запроса {Query}", query);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> CancelTaskAsync(Guid taskId)
    {
        _logger.LogInformation("Попытка остановить задачу{TaskId}", taskId);
        
        var task = await _repository.GetByIdAsync(taskId);
        if (task == null) return false;

        if (task.Metadata != null && task.Metadata.TryGetValue("externalJobId", out var externalJobId))
        {
            try
            {
                var cancelled = await _searchEngineClient.CancelJobAsync(externalJobId.ToString(), CancellationToken.None);
                if (cancelled)
                {
                    task.Status = TaskStatus.Cancelled;
                    await _repository.UpdateAsync(task);
                    _logger.LogInformation("Отменена задача {TaskId}", taskId);
                    return true;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка во время выполнения задачи {TaskId}", taskId);
            }
        }

        return false;
    }
}
