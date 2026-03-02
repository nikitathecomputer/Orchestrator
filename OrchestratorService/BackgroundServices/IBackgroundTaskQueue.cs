namespace OrchestratorService.BackgroundServices;

/// <summary>
/// Очередь фоновых задач для асинхронной обработки
/// </summary>
public interface IBackgroundTaskQueue
{
    /// <summary>
    /// Добавляет задачу в очередь для фоновой обработки
    /// </summary>
    /// <param name="workItem">Функция, представляющая фоновую задачу</param>
    ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem);

    /// <summary>
    /// Извлекает задачу из очереди для обработки
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Функция фоновой задачи</returns>
    ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(CancellationToken cancellationToken);
}