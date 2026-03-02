using OrchestratorService.Dtos;
using OrchestratorService.Models;

namespace OrchestratorService.Services;

/// <summary>
/// Основной сервис оркестрации поиска.
/// Управляет задачами индексации и поисковыми запросами.
/// </summary>
public interface IOrchestratorService
{
    /// <summary>
    /// Запускает процесс индексации для указанного источника
    /// </summary>
    /// <param name="sourceId">Идентификатор источника</param>
    /// <param name="sourcePath">Путь к источнику данных</param>
    /// <returns>Созданная задача индексации</returns>
    /// <exception cref="InvalidOperationException">Если источник уже индексируется</exception>
    Task<IndexingTask> StartIndexingAsync(string sourceId, string sourcePath);

    /// <summary>
    /// Получает статус задачи индексации
    /// </summary>
    /// <param name="taskId">Идентификатор задачи</param>
    /// <returns>Задача индексации или null</returns>
    Task<IndexingTask> GetTaskStatusAsync(Guid taskId);

    /// <summary>
    /// Получает все активные задачи индексации
    /// </summary>
    /// <returns>Коллекция задач в процессе выполнения</returns>
    Task<IEnumerable<IndexingTask>> GetActiveTasksAsync();

    /// <summary>
    /// Выполняет поиск по строке запроса
    /// </summary>
    /// <param name="query">Поисковый запрос</param>
    /// <param name="limit">Максимальное количество результатов</param>
    /// <returns>Результаты поиска</returns>
    Task<SearchResponseDto> SearchAsync(string query, int limit = 10);

    /// <summary>
    /// Отменяет задачу индексации
    /// </summary>
    /// <param name="taskId">Идентификатор задачи</param>
    /// <returns>true если отмена успешна</returns>
    Task<bool> CancelTaskAsync(Guid taskId);
}
