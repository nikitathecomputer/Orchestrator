using Microsoft.AspNetCore.Mvc;
using OrchestratorService.Dtos;
using OrchestratorService.Models;
using OrchestratorService.Services;

namespace OrchestratorService.Controllers;

/// <summary>
/// Контроллер для управления поиском и индексацией
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IOrchestratorService _orchestrator;

    public SearchController(IOrchestratorService orchestrator)
    {
        _orchestrator = orchestrator;
    }

    /// <summary>
    /// Запускает процесс индексации для указанного источника
    /// </summary>
    /// <param name="request">Данные для индексации (идентификатор и путь источника)</param>
    /// <returns>202 Accepted с созданной задачей</returns>
    /// <response code="202">Задача успешно создана и поставлена в очередь</response>
    /// <response code="409">Источник уже индексируется</response>
    [HttpPost("index")]
    [ProducesResponseType(typeof(IndexingTask), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IndexingTask>> StartIndexing([FromBody] StartIndexingRequest request)
    {
        try
        {
            var task = await _orchestrator.StartIndexingAsync(request.SourceId, request.SourcePath);
            return Accepted($"api/search/index/{task.Id}", task);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Получает статус задачи индексации
    /// </summary>
    /// <param name="taskId">Идентификатор задачи</param>
    /// <returns>Детали задачи индексации</returns>
    /// <response code="200">Задача найдена</response>
    /// <response code="404">Задача не найдена</response>
    [HttpGet("index/{taskId}")]
    [ProducesResponseType(typeof(IndexingTask), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IndexingTask>> GetIndexingStatus(Guid taskId)
    {
        var task = await _orchestrator.GetTaskStatusAsync(taskId);
        if (task == null) return NotFound();
        
        return Ok(task);
    }

    /// <summary>
    /// Получает список всех активных задач индексации
    /// </summary>
    /// <returns>Коллекция задач в процессе выполнения</returns>
    [HttpGet("index/active")]
    public async Task<ActionResult<IEnumerable<IndexingTask>>> GetActiveTasks()
    {
        var tasks = await _orchestrator.GetActiveTasksAsync();
        return Ok(tasks);
    }

    /// <summary>
    /// Отменяет задачу индексации
    /// </summary>
    /// <param name="taskId">Идентификатор задачи</param>
    /// <returns>204 No Content при успешной отмене</returns>
    [HttpDelete("index/{taskId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> CancelIndexing(Guid taskId)
    {
        var cancelled = await _orchestrator.CancelTaskAsync(taskId);
        if (!cancelled) return NotFound();
        
        return NoContent();
    }

    /// <summary>
    /// Выполняет поиск по строке запроса
    /// </summary>
    /// <param name="query">Поисковый запрос</param>
    /// <param name="limit">Максимальное количество результатов (по умолчанию 10)</param>
    /// <returns>Результаты поиска</returns>
    /// <response code="200">Успешный поиск</response>
    /// <response code="400">Пустой поисковый запрос</response>
    [HttpGet("search")]
    [ProducesResponseType(typeof(SearchResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SearchResponseDto>> Search([FromQuery] string query, [FromQuery] int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(query))
            return BadRequest(new { error = "Параметр запроса 'query' обязателен" });
        
        var results = await _orchestrator.SearchAsync(query, limit);
        return Ok(results);
    }
}
