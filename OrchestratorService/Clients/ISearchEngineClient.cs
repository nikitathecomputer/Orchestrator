using OrchestratorService.Dtos;

namespace OrchestratorService.Clients;

/// <summary>
/// Клиент для взаимодействия с внешним поисковым движком.
/// </summary>
public interface ISearchEngineClient
{
    /// <summary>
    /// Отправляет задачу на индексацию во внешний поисковый движок
    /// </summary>
    /// <param name="sourcePath">Путь к источнику данных для индексации</param>
    /// <param name="cancellationToken">Токен отмены операции</param>
    /// <returns>Результат с идентификатором задачи во внешнем сервисе</returns>
    Task<IndexingResult> SubmitIndexingJobAsync(string sourcePath, CancellationToken cancellationToken);

    /// <summary>
    /// Получает статус задачи индексации от внешнего сервиса
    /// </summary>
    /// <param name="jobId">Идентификатор задачи во внешнем сервисе</param>
    /// <param name="cancellationToken">Токен отмены операции</param>
    /// <returns>Текущий статус задачи</returns>
    Task<JobStatusDto> GetJobStatusAsync(string jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Выполняет поиск по строке запроса во внешнем сервисе
    /// </summary>
    /// <param name="query">Поисковый запрос</param>
    /// <param name="limit">Максимальное количество результатов</param>
    /// <param name="cancellationToken">Токен отмены операции</param>
    /// <returns>Результаты поиска с метаданными</returns>
    Task<SearchResponseDto> SearchAsync(string query, int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Отменяет задачу индексации во внешнем сервисе
    /// </summary>
    /// <param name="jobId">Идентификатор задачи во внешнем сервисе</param>
    /// <param name="cancellationToken">Токен отмены операции</param>
    /// <returns>true если отмена успешна, иначе false</returns>
    Task<bool> CancelJobAsync(string jobId, CancellationToken cancellationToken);
}
