var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres", port: 5432)
	.WithDataVolume()
	.WithPgAdmin(pgAdmin => pgAdmin.WithHostPort(5050));

var postgresDb = postgres.AddDatabase("postgresdb");

builder.AddProject<Projects.PostgresSQLDemo_Api>("api")
	.WithReference(postgresDb)
	.WaitFor(postgresDb);

builder.Build().Run();
