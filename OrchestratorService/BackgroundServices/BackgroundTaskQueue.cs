using System.Threading.Channels;

namespace OrchestratorService.BackgroundServices;

/// <summary>
/// Реализация очереди фоновых задач на основе System.Threading.Channels
/// </summary>
public class BackgroundTaskQueue : IBackgroundTaskQueue
{
    private readonly Channel<Func<CancellationToken, ValueTask>> _queue;
    private readonly ILogger<BackgroundTaskQueue> _logger;

    /// <summary>
    /// Инициализирует новую очередь с указанной емкостью
    /// </summary>
    /// <param name="capacity">Максимальный размер очереди</param>
    /// <param name="logger">Логгер</param>
    public BackgroundTaskQueue(int capacity, ILogger<BackgroundTaskQueue> logger)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait
        };
        _queue = Channel.CreateBounded<Func<CancellationToken, ValueTask>>(options);
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem)
    {
        if (workItem == null) throw new ArgumentNullException(nameof(workItem));
        
        await _queue.Writer.WriteAsync(workItem);
        _logger.LogDebug("Задача добавлена в очередь");
    }

    /// <inheritdoc />
    public async ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(CancellationToken cancellationToken)
    {
        var workItem = await _queue.Reader.ReadAsync(cancellationToken);
        _logger.LogDebug("Задача извлечена из очереди");
        return workItem;
    }
}
