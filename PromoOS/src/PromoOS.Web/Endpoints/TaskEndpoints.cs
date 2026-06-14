using Microsoft.EntityFrameworkCore;
using PromoOS.Web.Contracts;
using PromoOS.Web.Infrastructure.Data;
using PromoOS.Web.Infrastructure.Publishers.Repositories;
using PromoOS.Web.Models;

namespace PromoOS.Web.Endpoints;

public static class TaskEndpoints
{
    public static void MapTaskEndpoints(this IEndpointRouteBuilder builder)
    {
        var group = builder.MapGroup("/api/tasks").WithTags("Tasks");

        group.MapGet("/", async (TaskDbContext context) =>
        {
            var tasks = await context.TasksItems.ToListAsync();

            var response = tasks.Select(task => new TaskResponseDto
            (
                task.Id,
                task.Title,
                task.IsCompleted,
                task.CreatedAt,
                task.CompletedAt,
                task.Priority
            ));

            return Results.Ok(response);
        });

        group.MapGet("/{id:guid}", async (Guid id, TaskDbContext context) =>
        {
            var task = await context.TasksItems.FindAsync(id);

            if(task == null)
            {
                return Results.NotFound();
            }

            var response = new TaskResponseDto(
                task.Id,
                task.Title,
                task.IsCompleted,
                task.CreatedAt,
                task.CompletedAt,
                task.Priority
                );

            return Results.Ok(response);
        });

        group.MapDelete("/{id:guid}", async (Guid id, TaskDbContext context) =>
        {
            var task = await context.TasksItems.FindAsync(id);
            
            if (task == null)
            {
                return Results.NotFound();
            }
            
            context.TasksItems.Remove(task);
            
            await context.SaveChangesAsync();

            return Results.NoContent();
        });

        group.MapPost("/", async (CreateTaskDTO request, TaskDbContext context) =>
        {
            if(string.IsNullOrWhiteSpace(request.Title)
            || request.Title.Length > 200)
            {
                return Results.BadRequest("Title is required and should not exceed 200 characters.");
            }

            var task = new TaskItem
            {
                Title = request.Title,
                Priority = request.Priority,
                IsCompleted = false,
                CreatedAt = DateTimeOffset.UtcNow,
                CompletedAt = null
            };

            context.TasksItems.Add(task);

            await context.SaveChangesAsync();

            var response = new TaskResponseDto
            (
                task.Id,
                task.Title,
                task.IsCompleted,
                task.CreatedAt,
                task.CompletedAt,
                task.Priority
            );

            return Results.Created($"/api/tasks/{task.Id}", response);
        });

        group.MapPut("/{id:guid}/complete", async (Guid id, TaskDbContext context, IRabbitPublisher publisher) =>
        {
            var task = await context.TasksItems.FindAsync(id);

            if (task == null) return Results.NotFound();
            
            if(task.IsCompleted) return Results.Conflict("Task is already completed.");

            task.IsCompleted = true;

            task.CompletedAt = DateTimeOffset.UtcNow;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Results.Conflict("The task was updated by another process.");
            }

            await publisher.PublishAsync(new TaskCompletedEvent
            (
                task.Id,
                task.Title,
                task.CompletedAt.Value,
                task.Priority.ToString()),
                CancellationToken.None
            );

            var response = new TaskResponseDto
            (
                task.Id,
                task.Title,
                task.IsCompleted,
                task.CreatedAt,
                task.CompletedAt,
                task.Priority
            );

            return Results.Ok(response);
        });
    }
}
