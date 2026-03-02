using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using OrchestratorService.BackgroundServices;
using OrchestratorService.Clients;
using OrchestratorService.Dtos;
using OrchestratorService.Models;
using OrchestratorService.Repositories;
using TaskStatus = OrchestratorService.Models.TaskStatus;

namespace OrchestratorService.Tests
{
    /// <summary>
    /// Тесты оркестрационной логики с использованием mock внешнего сервиса
    /// </summary>
    public class OrchestrationLogicTests
    {
        private readonly Mock<IIndexingTaskRepository> _repositoryMock;
        private readonly Mock<ISearchEngineClient> _searchEngineMock;
        private readonly Mock<ILogger<OrchestratorService.Services.OrchestratorService>> _loggerMock;
        private readonly Mock<IBackgroundTaskQueue> _taskQueueMock;
        private readonly OrchestratorService.Services.OrchestratorService _service;

        public OrchestrationLogicTests()
        {
            _repositoryMock = new Mock<IIndexingTaskRepository>();
            _searchEngineMock = new Mock<ISearchEngineClient>();
            _loggerMock = new Mock<ILogger<OrchestratorService.Services.OrchestratorService>>();
            _taskQueueMock = new Mock<IBackgroundTaskQueue>();
            
            _service = new OrchestratorService.Services.OrchestratorService(
                _repositoryMock.Object,
                _searchEngineMock.Object,
                _loggerMock.Object,
                _taskQueueMock.Object
            );
        }

        [Fact]
        public async Task StartIndexing_WithNewSource_ShouldCreateTaskAndQueueIt()
        {
            // Arrange
            var sourceId = "documents-2024";
            var sourcePath = "/mnt/data/docs";
            
            _repositoryMock.Setup(x => x.ExistsForSourceAsync(sourceId))
                .ReturnsAsync(false);
            
            _repositoryMock.Setup(x => x.AddAsync(It.IsAny<IndexingTask>()))
                .ReturnsAsync((IndexingTask task) => task);

            Func<CancellationToken, ValueTask> capturedWorkItem = null;
            _taskQueueMock.Setup(x => x.QueueBackgroundWorkItemAsync(It.IsAny<Func<CancellationToken, ValueTask>>()))
                .Callback<Func<CancellationToken, ValueTask>>(workItem => capturedWorkItem = workItem)
                .Returns(ValueTask.CompletedTask);

            // Act
            var result = await _service.StartIndexingAsync(sourceId, sourcePath);

            // Assert
            result.Should().NotBeNull();
            result.SourceId.Should().Be(sourceId);
            result.Status.Should().Be(TaskStatus.Pending);
            
            _repositoryMock.Verify(x => x.AddAsync(It.Is<IndexingTask>(t => 
                t.SourceId == sourceId && 
                t.Status == TaskStatus.Pending)), Times.Once);
            
            _taskQueueMock.Verify(x => x.QueueBackgroundWorkItemAsync(It.IsAny<Func<CancellationToken, ValueTask>>()), Times.Once);
            capturedWorkItem.Should().NotBeNull();
        }

        [Fact]
        public async Task StartIndexing_WithExistingSource_ShouldThrowAndNotCreateTask()
        {
            // Arrange
            var sourceId = "existing-docs";
            
            _repositoryMock.Setup(x => x.ExistsForSourceAsync(sourceId))
                .ReturnsAsync(true);

            // Act
            Func<Task> act = async () => await _service.StartIndexingAsync(sourceId, "/path");

            // Assert
            await act.Should().ThrowAsync<InvalidOperationException>()
                .WithMessage($"Индексация уже запущена для источника {sourceId}");
            
            _repositoryMock.Verify(x => x.AddAsync(It.IsAny<IndexingTask>()), Times.Never);
            _taskQueueMock.Verify(x => x.QueueBackgroundWorkItemAsync(It.IsAny<Func<CancellationToken, ValueTask>>()), Times.Never);
        }

        [Fact]
        public async Task GetTaskStatus_ShouldReturnCorrectTask_WhenTaskExists()
        {
            // Arrange
            var taskId = Guid.NewGuid();
            var expectedTask = new IndexingTask
            {
                Id = taskId,
                SourceId = "source-123",
                Status = TaskStatus.Processing,
                CreatedAt = DateTime.UtcNow.AddMinutes(-5)
            };

            _repositoryMock.Setup(x => x.GetByIdAsync(taskId))
                .ReturnsAsync(expectedTask);

            // Act
            var result = await _service.GetTaskStatusAsync(taskId);

            // Assert
            result.Should().BeEquivalentTo(expectedTask);
        }

        [Fact]
        public async Task GetTaskStatus_ShouldReturnNull_WhenTaskNotExists()
        {
            // Arrange
            var taskId = Guid.NewGuid();
            _repositoryMock.Setup(x => x.GetByIdAsync(taskId))
                .ReturnsAsync((IndexingTask)null);

            // Act
            var result = await _service.GetTaskStatusAsync(taskId);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task Search_WithValidQuery_ShouldReturnResultsFromExternalService()
        {
            // Arrange
            var query = "important documents";
            var expectedResponse = new SearchResponseDto
            {
                Results = new List<SearchResultDto>
                {
                    new SearchResultDto 
                    { 
                        Id = "doc1", 
                        Title = "Document 1", 
                        Score = 0.95,
                        Excerpt = "This is important document about...",
                        SourceId = "source-1"
                    },
                    new SearchResultDto 
                    { 
                        Id = "doc2", 
                        Title = "Document 2", 
                        Score = 0.87,
                        Excerpt = "Another important document...",
                        SourceId = "source-1"
                    }
                },
                TotalCount = 2,
                QueryTimeMs = 145
            };

            _searchEngineMock.Setup(x => x.SearchAsync(query, 10, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedResponse);

            // Act
            var result = await _service.SearchAsync(query);

            // Assert
            result.Should().BeEquivalentTo(expectedResponse);
            _searchEngineMock.Verify(x => x.SearchAsync(query, 10, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CancelTask_WithValidTaskAndExternalJob_ShouldCancelBoth()
        {
            // Arrange
            var taskId = Guid.NewGuid();
            var externalJobId = "ext-job-456";
            var task = new IndexingTask
            {
                Id = taskId,
                SourceId = "source-123",
                Status = TaskStatus.Processing,
                Metadata = new Dictionary<string, object> { ["externalJobId"] = externalJobId }
            };

            _repositoryMock.Setup(x => x.GetByIdAsync(taskId))
                .ReturnsAsync(task);
            
            _searchEngineMock.Setup(x => x.CancelJobAsync(externalJobId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            // Act
            var result = await _service.CancelTaskAsync(taskId);

            // Assert
            result.Should().BeTrue();
            task.Status.Should().Be(TaskStatus.Cancelled);
            _repositoryMock.Verify(x => x.UpdateAsync(task), Times.Once);
            _searchEngineMock.Verify(x => x.CancelJobAsync(externalJobId, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CancelTask_WithNoExternalJobId_ShouldReturnFalse()
        {
            // Arrange
            var taskId = Guid.NewGuid();
            var task = new IndexingTask
            {
                Id = taskId,
                SourceId = "source-123",
                Status = TaskStatus.Processing,
                Metadata = null
            };

            _repositoryMock.Setup(x => x.GetByIdAsync(taskId))
                .ReturnsAsync(task);

            // Act
            var result = await _service.CancelTaskAsync(taskId);

            // Assert
            result.Should().BeFalse();
            task.Status.Should().NotBe(TaskStatus.Cancelled);
            _searchEngineMock.Verify(x => x.CancelJobAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetActiveTasks_ShouldReturnOnlyProcessingTasks()
        {
            // Arrange
            var activeTasks = new List<IndexingTask>
            {
                new IndexingTask { Id = Guid.NewGuid(), Status = TaskStatus.Processing },
                new IndexingTask { Id = Guid.NewGuid(), Status = TaskStatus.Processing }
            };

            _repositoryMock.Setup(x => x.GetByStatusAsync(TaskStatus.Processing))
                .ReturnsAsync(activeTasks);

            // Act
            var result = await _service.GetActiveTasksAsync();

            // Assert
            result.Should().HaveCount(2);
            result.Should().AllSatisfy(task => task.Status.Should().Be(TaskStatus.Processing));
        }

        [Fact]
        public async Task GetActiveTasks_ShouldReturnEmpty_WhenNoActiveTasks()
        {
            // Arrange
            _repositoryMock.Setup(x => x.GetByStatusAsync(TaskStatus.Processing))
                .ReturnsAsync(new List<IndexingTask>());

            // Act
            var result = await _service.GetActiveTasksAsync();

            // Assert
            result.Should().BeEmpty();
        }
    }
}