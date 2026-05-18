using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddDbContext<TodoDb>(options => options.UseInMemoryDatabase("Todos"));

// Allow the Vue dev server during development.
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TodoDb>();
    db.Database.EnsureCreated();

    if (!db.Todos.Any())
    {
        db.Todos.AddRange(
            new TodoItem { Title = "Build the todo list app", Completed = true },
            new TodoItem { Title = "Add tests", Completed = false },
            new TodoItem { Title = "Implement a design library", Completed = false },
            new TodoItem { Title = "Implement typed endpoints", Completed = false });
        db.SaveChanges();
    }
}

app.MapGet("/api/todos", async (TodoDb db) =>
    await db.Todos
        .OrderByDescending(todo => todo.Id)
        .Select(todo => todo.ToResponse())
        .ToListAsync())
    .WithName("GetTodos");

app.MapPost("/api/todos", async (CreateTodoRequest request, TodoDb db) =>
{
    var title = request.Title.Trim();

    if (string.IsNullOrWhiteSpace(title))
    {
        return Results.BadRequest(new { message = "Title is required." });
    }

    var todo = new TodoItem
    {
        Title = title,
        Completed = false
    };

    db.Todos.Add(todo);
    await db.SaveChangesAsync();

    return Results.Created($"/api/todos/{todo.Id}", todo.ToResponse());
})
.WithName("CreateTodo");

app.MapPatch("/api/todos/{id:int}", async (int id, UpdateTodoRequest request, TodoDb db) =>
{
    var todo = await db.Todos.FindAsync(id);

    if (todo is null)
    {
        return Results.NotFound();
    }

    todo.Completed = request.Completed;
    await db.SaveChangesAsync();

    return Results.Ok(todo.ToResponse());
})
.WithName("UpdateTodo");

app.MapDelete("/api/todos/{id:int}", async (int id, TodoDb db) =>
{
    var todo = await db.Todos.FindAsync(id);

    if (todo is null)
    {
        return Results.NotFound();
    }

    db.Todos.Remove(todo);
    await db.SaveChangesAsync();

    return Results.NoContent();
})
.WithName("DeleteTodo");

app.MapDelete("/api/todos/completed", async (TodoDb db) =>
{
    var completedTodos = await db.Todos
        .Where(todo => todo.Completed)
        .ToListAsync();

    db.Todos.RemoveRange(completedTodos);
    await db.SaveChangesAsync();

    return Results.NoContent();
})
.WithName("ClearCompletedTodos");

app.Run();

record TodoResponse(int Id, string Title, bool Completed);

record CreateTodoRequest(string Title);

record UpdateTodoRequest(bool Completed);

static class TodoItemExtensions
{
    public static TodoResponse ToResponse(this TodoItem todo) =>
        new(todo.Id, todo.Title, todo.Completed);
}
