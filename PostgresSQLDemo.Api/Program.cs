using Scalar.AspNetCore;
using System.Text.Json;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/", () => Results.Redirect("/scalar/v1"));
}

app.UseHttpsRedirection();

await SeedDataAsync(app.Configuration);

app.MapGet("/jobs", async (IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("Missing PostgreSQL connection string: postgresdb");
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string sql = "SELECT id, jobtitle, country, rate, details::text FROM jobs ORDER BY id";
    await using var command = new NpgsqlCommand(sql, connection);
    await using var reader = await command.ExecuteReaderAsync();

    var jobs = new List<Job>();
    while (await reader.ReadAsync())
    {
        jobs.Add(new Job(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            ParseDetails(reader.GetString(4))));
    }

    return Results.Ok(jobs);
})
.WithName("GetJobs")
.WithTags("Jobs")
.WithSummary("Get all jobs")
.WithDescription("Returns all job records from the jobs table.")
.Produces<List<Job>>(StatusCodes.Status200OK)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapGet("/jobs/{id:int}", async (int id, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("Missing PostgreSQL connection string: postgresdb");
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string sql = "SELECT id, jobtitle, country, rate, details::text FROM jobs WHERE id = @id";
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("id", id);

    await using var reader = await command.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        return Results.NotFound();
    }

    var job = new Job(
        reader.GetInt32(0),
        reader.GetString(1),
        reader.GetString(2),
        reader.GetDecimal(3),
        ParseDetails(reader.GetString(4)));

    return Results.Ok(job);
})
.WithName("GetJobById")
.WithTags("Jobs")
.WithSummary("Get job by id")
.WithDescription("Returns a single job record by id.")
.Produces<Job>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapGet("/jobs/search", async (string? skill, string? department, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("Missing PostgreSQL connection string: postgresdb");
    }

    if (string.IsNullOrWhiteSpace(skill) && string.IsNullOrWhiteSpace(department))
    {
        return Results.BadRequest("At least one query parameter is required: 'skill' or 'department'.");
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string sql = """
        SELECT id, jobtitle, country, rate, details::text
        FROM jobs
        WHERE
            (
                @skill IS NULL OR EXISTS (
                    SELECT 1
                    FROM jsonb_array_elements_text(details->'skills') AS s(skill)
                    WHERE lower(s.skill) = lower(@skill)
                )
            )
            AND
            (
                @department IS NULL OR lower(details->>'department') = lower(@department)
            )
        ORDER BY id;
        """;

    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("skill", string.IsNullOrWhiteSpace(skill) ? DBNull.Value : skill);
    command.Parameters.AddWithValue("department", string.IsNullOrWhiteSpace(department) ? DBNull.Value : department);

    await using var reader = await command.ExecuteReaderAsync();
    var jobs = new List<Job>();

    while (await reader.ReadAsync())
    {
        jobs.Add(new Job(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            ParseDetails(reader.GetString(4))));
    }

    return Results.Ok(jobs);
})
.WithName("SearchJobsBySkill")
.WithTags("Jobs")
.WithSummary("Search jobs by JSONB filters")
.WithDescription("Returns jobs filtered by details.skills and/or details.department (case-insensitive).")
.Produces<List<Job>>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapPost("/jobs", async (CreateOrUpdateJobRequest request, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("Missing PostgreSQL connection string: postgresdb");
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string sql = "INSERT INTO jobs (jobtitle, country, rate, details) VALUES (@jobtitle, @country, @rate, @details::jsonb) RETURNING id";
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("jobtitle", request.JobTitle);
    command.Parameters.AddWithValue("country", request.Country);
    command.Parameters.AddWithValue("rate", request.Rate);
    command.Parameters.AddWithValue("details", GetDetailsJson(request.Details));

    var newId = (int)(await command.ExecuteScalarAsync() ?? 0);
    var createdJob = new Job(newId, request.JobTitle, request.Country, request.Rate, request.Details);

    return Results.Created($"/jobs/{newId}", createdJob);
})
.WithName("CreateJob")
.WithTags("Jobs")
.WithSummary("Create job")
.WithDescription("Creates a new job record.")
.Produces<Job>(StatusCodes.Status201Created)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapPut("/jobs/{id:int}", async (int id, CreateOrUpdateJobRequest request, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("Missing PostgreSQL connection string: postgresdb");
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string sql = "UPDATE jobs SET jobtitle = @jobtitle, country = @country, rate = @rate, details = @details::jsonb WHERE id = @id";
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("id", id);
    command.Parameters.AddWithValue("jobtitle", request.JobTitle);
    command.Parameters.AddWithValue("country", request.Country);
    command.Parameters.AddWithValue("rate", request.Rate);
    command.Parameters.AddWithValue("details", GetDetailsJson(request.Details));

    var affectedRows = await command.ExecuteNonQueryAsync();
    if (affectedRows == 0)
    {
        return Results.NotFound();
    }

    return Results.Ok(new Job(id, request.JobTitle, request.Country, request.Rate, request.Details));
})
.WithName("UpdateJob")
.WithTags("Jobs")
.WithSummary("Update job")
.WithDescription("Updates an existing job record by id.")
.Produces<Job>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status404NotFound)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapDelete("/jobs/{id:int}", async (int id, IConfiguration configuration) =>
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return Results.Problem("Missing PostgreSQL connection string: postgresdb");
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string sql = "DELETE FROM jobs WHERE id = @id";
    await using var command = new NpgsqlCommand(sql, connection);
    command.Parameters.AddWithValue("id", id);

    var affectedRows = await command.ExecuteNonQueryAsync();
    return affectedRows == 0 ? Results.NotFound() : Results.NoContent();
})
.WithName("DeleteJob")
.WithTags("Jobs")
.WithSummary("Delete job")
.WithDescription("Deletes a job record by id.")
.Produces(StatusCodes.Status204NoContent)
.Produces(StatusCodes.Status404NotFound)
.ProducesProblem(StatusCodes.Status500InternalServerError);

app.MapDefaultEndpoints();

app.Run();

static async Task SeedDataAsync(IConfiguration configuration)
{
    var connectionString = configuration.GetConnectionString("postgresdb");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        return;
    }

    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();

    const string createTableSql = """
        CREATE TABLE IF NOT EXISTS jobs (
            id INTEGER GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
            jobtitle TEXT NOT NULL,
            country TEXT NOT NULL,
            rate NUMERIC(10,2) NOT NULL,
            details JSONB NOT NULL DEFAULT '{}'::jsonb
        );
        """;

    await using (var createTableCommand = new NpgsqlCommand(createTableSql, connection))
    {
        await createTableCommand.ExecuteNonQueryAsync();
    }

    const string ensureColumnSql = "ALTER TABLE jobs ADD COLUMN IF NOT EXISTS details JSONB NOT NULL DEFAULT '{}'::jsonb;";
    await using (var ensureColumnCommand = new NpgsqlCommand(ensureColumnSql, connection))
    {
        await ensureColumnCommand.ExecuteNonQueryAsync();
    }

    await using var countCommand = new NpgsqlCommand("SELECT COUNT(*) FROM jobs", connection);
    var count = (long)(await countCommand.ExecuteScalarAsync() ?? 0L);

    if (count > 0)
    {
        return;
    }

    const string insertSql = """
        INSERT INTO jobs (jobtitle, country, rate, details)
        VALUES
            ('Software Engineer', 'USA', 80.00, '{"department":"Platform","skills":[".NET","PostgreSQL","Docker"],"remote":true}'::jsonb),
            ('Data Analyst', 'Germany', 55.00, '{"department":"Data","skills":["SQL","Power BI"],"remote":false}'::jsonb),
            ('DevOps Engineer', 'India', 45.00, '{"department":"Infrastructure","skills":["Kubernetes","CI/CD"],"remote":true}'::jsonb);
        """;

    await using var insertCommand = new NpgsqlCommand(insertSql, connection);
    await insertCommand.ExecuteNonQueryAsync();
}

static JsonElement ParseDetails(string json)
{
    return JsonSerializer.Deserialize<JsonElement>(json);
}

static string GetDetailsJson(JsonElement details)
{
    return details.ValueKind == JsonValueKind.Undefined ? "{}" : details.GetRawText();
}

record Job(int Id, string JobTitle, string Country, decimal Rate, JsonElement Details);
record CreateOrUpdateJobRequest(string JobTitle, string Country, decimal Rate, JsonElement Details);
