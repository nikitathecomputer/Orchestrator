using OrchestratorService.Dtos;

namespace OrchestratorService.Clients;

/// <summary>
/// Мок-реализация клиента поискового движка для тестирования.
/// Имитирует поведение реального сервиса с случайными задержками и результатами.
/// </summary>
public class MockSearchEngineClient : ISearchEngineClient
{
    private readonly ILogger<MockSearchEngineClient> _logger;
    private readonly Dictionary<string, JobStatusDto> _jobs = new();
    private readonly Random _random = new();

    public MockSearchEngineClient(ILogger<MockSearchEngineClient> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IndexingResult> SubmitIndexingJobAsync(string sourcePath, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Отправлена задча во внешний поисковой движок: {SourcePath}", sourcePath);
        await Task.Delay(100, cancellationToken);
        
        var jobId = Guid.NewGuid().ToString();
        var status = _random.Next(3) switch
        {
            0 => JobStatus.Pending,
            1 => JobStatus.Running,
            _ => JobStatus.Completed
        };
        
        _jobs[jobId] = new JobStatusDto { Id = jobId, State = status };
        
        return new IndexingResult 
        { 
            JobId = jobId, 
            Status = status,
            EstimatedTimeSeconds = _random.Next(10, 60)
        };
    }

    /// <inheritdoc />
    public async Task<JobStatusDto> GetJobStatusAsync(string jobId, CancellationToken cancellationToken)
    {
        await Task.Delay(50, cancellationToken);
        
        if (!_jobs.ContainsKey(jobId))
            throw new KeyNotFoundException($"Задача {jobId} не найдена");
            
        var job = _jobs[jobId];
        if (job.State == JobStatus.Running && _random.Next(5) == 0)
            job.State = JobStatus.Completed;
        else if (job.State == JobStatus.Pending && _random.Next(3) == 0)
            job.State = JobStatus.Running;
            
        return job;
    }

    /// <inheritdoc />
    public async Task<SearchResponseDto> SearchAsync(string query, int limit, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Выполнение поискоого запроса {Query} с максимальным количеством результатов: {Limit}",
            query, limit);
        await Task.Delay(200, cancellationToken);
        
        var results = new List<SearchResultDto>();
        for (int i = 0; i < _random.Next(1, limit); i++)
        {
            results.Add(new SearchResultDto
            {
                Id = Guid.NewGuid().ToString(),
                Title = $"Результат {i + 1} для запроса '{query}'",
                Excerpt = $"Свопадение {i + 1}",
                Score = _random.NextDouble(),
                SourceId = $"source-{_random.Next(1, 5)}",
                IndexedAt = DateTime.UtcNow.AddMinutes(-_random.Next(60))
            });
        }
        
        return new SearchResponseDto 
        { 
            Results = results.OrderByDescending(r => r.Score).ToList(),
            TotalCount = results.Count,
            QueryTimeMs = _random.Next(50, 500)
        };
    }

    /// <inheritdoc />
    public Task<bool> CancelJobAsync(string jobId, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Попытка отменить задачу {JobId}", jobId);
        
        if (_jobs.ContainsKey(jobId))
        {
            _jobs[jobId].State = JobStatus.Cancelled;
            _logger.LogInformation("Задача отменена: {JobId}", jobId);
            return Task.FromResult(true);
        }
        
        _logger.LogWarning("Не удалось отменить задачу: {JobId} - задача не найдена", jobId);
        return Task.FromResult(false);
    }
}
