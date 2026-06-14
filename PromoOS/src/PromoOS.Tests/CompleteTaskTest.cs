using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PromoOS.Web.Infrastructure.Data;
using PromoOS.Web.Infrastructure.Publishers.Repositories;
using System.Net.Http.Json;
using System.Net;
using PromoOS.Web.Models;
using Microsoft.AspNetCore.TestHost;

namespace PromoOS.Tests;

public class CompleteTaskTest : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly MockRabbitPublisher _publisher;
    private readonly HttpClient _client;

    public CompleteTaskTest()
    {
        var testDbName = $"Db_{Guid.NewGuid()}";

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                var descriptions = services
                    .Where(d => d.ServiceType.FullName?.Contains("DbContext") == true
                             || d.ServiceType == typeof(TaskDbContext))
                    .ToList();


                foreach (var description in descriptions)
                {
                    services.Remove(description);

                }

                services.AddDbContext<TaskDbContext>(opt =>
                    opt.UseInMemoryDatabase(testDbName));

                var rabbitDescription = services.SingleOrDefault(d => d.ServiceType == typeof(IRabbitPublisher));

                if (rabbitDescription != null) services.Remove(rabbitDescription);

                services.AddSingleton<IRabbitPublisher>(_publisher);

            });
        });

        _publisher = new MockRabbitPublisher();
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task CompletedTaskUpdateAndPublish()
    {
        var newTask = new {Title = "Test Task", Priority = Priority.High };

        var postResponse = await _client.PostAsJsonAsync("/api/tasks", newTask);

        Assert.Equal(HttpStatusCode.Created, postResponse.StatusCode);

        var createdTask = await postResponse.Content.ReadFromJsonAsync<TaskItem>();

        Assert.NotNull(createdTask);
        
        Assert.False(createdTask!.IsCompleted);
        
        Assert.Null(createdTask.CompletedAt);

        var putResponse = await _client.PutAsync($"/api/tasks/{createdTask.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, putResponse.StatusCode);

        var completedTask = await putResponse.Content.ReadFromJsonAsync<TaskItem>();

        Assert.NotNull(completedTask);
        
        Assert.True(completedTask!.IsCompleted);
        
        Assert.NotNull(completedTask.CompletedAt);

        Assert.Equal(1, _publisher.PublishCallCount);

        Assert.NotNull(_publisher.TaskCompletedEvent);

        Assert.Equal(createdTask.Id, _publisher.TaskCompletedEvent!.TaskId);

        Assert.Equal("Test Task", _publisher.TaskCompletedEvent!.Title);

        Assert.Equal(Priority.High.ToString(), _publisher.TaskCompletedEvent!.Priority);
    }

    [Fact]
    public async Task CompletedTaskAlreadyCompleted()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { Title = "Test Task", Priority = Priority.Low });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskItem>();

        Assert.NotNull(task);

        var firstComplete = await _client.PutAsync($"/api/tasks/{task!.Id}/complete", null);

        Assert.Equal(HttpStatusCode.OK, firstComplete.StatusCode);

        var secondComplete = await _client.PutAsync($"/api/tasks/{task.Id}/complete", null);

        Assert.Equal(HttpStatusCode.Conflict, secondComplete.StatusCode);
    }

    [Fact]
    public async Task CreateTaskInvalidTitle()
    {
        var emptyTitle = await _client.PostAsJsonAsync("/api/tasks", new { Title = "" });

        Assert.Equal(HttpStatusCode.BadRequest, emptyTitle.StatusCode);

        var longTitle = await _client.PostAsJsonAsync("/api/tasks", new { Title = new string('X', 201) });

        Assert.Equal(HttpStatusCode.BadRequest, longTitle.StatusCode);

        var nullTitle = await _client.PostAsJsonAsync("/api/tasks", new { Title = (string?)null });

        Assert.Equal(HttpStatusCode.BadRequest, nullTitle.StatusCode);
    }

    [Fact]
    public async Task GetTasks()
    {
        await _client.PostAsJsonAsync("/api/tasks", new { Title = "1", Priority = Priority.Low});

        await _client.PostAsJsonAsync("/api/tasks", new { Title = "2", Priority = Priority.Medium});

        await _client.PostAsJsonAsync("/api/tasks", new { Title = "3", Priority = Priority.High});

        var response = await _client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var tasks = await response.Content.ReadFromJsonAsync<List<TaskItem>>();

        Assert.NotNull(tasks);

        Assert.Equal(3, tasks!.Count);
    }

    [Fact]
    public async Task DeleteTask()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { Title = "Test Task", Priority = Priority.Low });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var task = await response.Content.ReadFromJsonAsync<TaskItem>();

        Assert.NotNull(task);

        var deleteResponse = await _client.DeleteAsync($"/api/tasks/{task!.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }
}