using OrchestratorService.Models;
using TaskStatus = OrchestratorService.Models.TaskStatus;

namespace OrchestratorService.Repositories;

/// <summary>
/// Репозиторий для управления мета-информацией о задачах индексации.
/// Обеспечивает CRUD операции и хранение состояния задач.
/// </summary>
public interface IIndexingTaskRepository
{
    /// <summary>
    /// Получает задачу индексации по её уникальному идентификатору.
    /// </summary>
    /// <param name="id">Уникальный идентификатор задачи</param>
    /// <returns>Задача индексации или null, если не найдена</returns>
    Task<IndexingTask> GetByIdAsync(Guid id);

    /// <summary>
    /// Получает все задачи индексации с указанным статусом.
    /// Используется для мониторинга и восстановления после сбоев.
    /// </summary>
    /// <param name="status">Статус задач для фильтрации</param>
    /// <returns>Коллекция задач с указанным статусом</returns>
    Task<IEnumerable<IndexingTask>> GetByStatusAsync(TaskStatus status);

    /// <summary>
    /// Добавляет новую задачу индексации в репозиторий.
    /// </summary>
    /// <param name="task">Задача индексации для добавления</param>
    /// <returns>Добавленная задача с обновленными полями</returns>
    Task<IndexingTask> AddAsync(IndexingTask task);

    /// <summary>
    /// Обновляет существующую задачу индексации.
    /// Используется для изменения статуса, добавления ошибок и метаданных.
    /// </summary>
    /// <param name="task">Задача с обновленными данными</param>
    Task UpdateAsync(IndexingTask task);

    /// <summary>
    /// Проверяет, существует ли активная задача индексации для указанного источника.
    /// Используется для обеспечения идемпотентности.
    /// </summary>
    /// <param name="sourceId">Идентификатор источника</param>
    /// <returns>true если задача уже существует, иначе false</returns>
    Task<bool> ExistsForSourceAsync(string sourceId);
}
