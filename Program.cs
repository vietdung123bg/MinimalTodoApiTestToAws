using Microsoft.EntityFrameworkCore;
using MinimalTodoApi.Data;
using MinimalTodoApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Determine connection string source
string? connectionString = builder.Configuration.GetConnectionString("TodoDb");
string connectionSource = "Configuration";

if (args.Length > 0)
{
    connectionString = args[0];
    connectionSource = "CommandLine";
}

// Register DbContext
builder.Services.AddDbContext<TodoDb>(options =>
    options.UseSqlServer(connectionString));

// Store source info for later use in endpoints
builder.Services.AddSingleton(new ConnectionInfo
{
    Source = connectionSource,
    ConnectionString = connectionString
});

var app = builder.Build();

// Configure the API endpoints

// Get all todo items
app.MapGet("/hello-world", async context =>
{
    await context.Response.WriteAsync("Hello, this is plain text!");
});

// Get all todo items
app.MapGet("/todos", async (TodoDb db) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync())
            return ApiResponse.Error("Database connection failed", 503);

        var todos = await db.Todos.ToListAsync();
        return ApiResponse.Success(todos);
    }
    catch (Exception ex)
    {
        return ApiResponse.Error("Unexpected error", 500, ex.Message);
    }
});

// Get completed todo items
app.MapGet("/todos/complete", async (TodoDb db) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync())
            return ApiResponse.Error("Database connection failed", 503);

        var todos = await db.Todos.Where(t => t.IsComplete).ToListAsync();
        return ApiResponse.Success(todos);
    }
    catch (Exception ex)
    {
        return ApiResponse.Error("Unexpected error", 500, ex.Message);
    }
});

// Get a specific todo item by ID
app.MapGet("/todos/{id}", async (Guid id, TodoDb db) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync())
            return ApiResponse.Error("Database connection failed", 503);

        var todo = await db.Todos.FindAsync(id);
        return todo is not null
            ? ApiResponse.Success(todo)
            : ApiResponse.Error("Todo not found", 404);
    }
    catch (Exception ex)
    {
        return ApiResponse.Error("Unexpected error", 500, ex.Message);
    }
});

// Create a new todo item
app.MapPost("/todos", async (Todo todo, TodoDb db) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync())
            return ApiResponse.Error("Database connection failed", 503);

        db.Todos.Add(todo);
        await db.SaveChangesAsync();
        return ApiResponse.Success(todo, "Todo created", 201);
    }
    catch (Exception ex)
    {
        return ApiResponse.Error("Unexpected error", 500, ex.Message);
    }
});

// Update an existing todo item
app.MapPut("/todos/{id}", async (Guid id, Todo inputTodo, TodoDb db) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync())
            return ApiResponse.Error("Database connection failed", 503);

        var todo = await db.Todos.FindAsync(id);
        if (todo is null) return ApiResponse.Error("Todo not found", 404);

        todo.Name = inputTodo.Name;
        todo.IsComplete = inputTodo.IsComplete;
        await db.SaveChangesAsync();
        return ApiResponse.Success(null, "Todo updated", 204);
    }
    catch (Exception ex)
    {
        return ApiResponse.Error("Unexpected error", 500, ex.Message);
    }
});

// Delete a todo item
app.MapDelete("/todos/{id}", async (Guid id, TodoDb db) =>
{
    try
    {
        if (!await db.Database.CanConnectAsync())
            return ApiResponse.Error("Database connection failed", 503);

        var todo = await db.Todos.FindAsync(id);
        if (todo is null) return ApiResponse.Error("Todo not found", 404);

        db.Todos.Remove(todo);
        await db.SaveChangesAsync();
        return ApiResponse.Success(null, "Todo deleted", 204);
    }
    catch (Exception ex)
    {
        return ApiResponse.Error("Unexpected error", 500, ex.Message);
    }
});

// Health check endpoint for database connection
app.MapGet("/health/db", async (TodoDb db, ConnectionInfo connInfo) =>
{
    try
    {
        if (await db.Database.CanConnectAsync())
        {
            return ApiResponse.Success(
                data: new { ConnectionSource = connInfo.Source },
                message: $"Database connection successful by {connInfo.Source}",
                httpCode: 200
            );
        }
        else
        {
            return ApiResponse.Error(
                message: $"Database connection failed by {connInfo.Source}",
                httpCode: 503,
                error: "Unable to connect to database"
            );
        }
    }
    catch (Exception ex)
    {
        return ApiResponse.Error(
            message: $"Unexpected error by connection string {connInfo.Source}",
            httpCode: 500,
            error: $"Error Message Detail: {ex.Message}"
        );
    }
});

app.Run();