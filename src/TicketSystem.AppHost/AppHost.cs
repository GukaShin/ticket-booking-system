var builder = DistributedApplication.CreateBuilder(args);

// Backing services
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();
var ticketdb = postgres.AddDatabase("ticketdb");

var redis = builder.AddRedis("redis");

var rabbitmq = builder.AddRabbitMQ("messaging")
    .WithManagementPlugin();

// API
var api = builder.AddProject<Projects.TicketSystem_Api>("api")
    .WithReference(ticketdb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WaitFor(ticketdb)
    .WaitFor(redis)
    .WaitFor(rabbitmq)
    .WithExternalHttpEndpoints();

// Worker (consumers + reservation sweeper)
builder.AddProject<Projects.TicketSystem_Worker>("worker")
    .WithReference(ticketdb)
    .WithReference(redis)
    .WithReference(rabbitmq)
    .WaitFor(ticketdb)
    .WaitFor(redis)
    .WaitFor(rabbitmq);

// React frontend
builder.AddNpmApp("frontend", "../../frontend", "dev")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_URL", api.GetEndpoint("http"))
    .WithHttpEndpoint(env: "PORT", port: 5173)
    .WithExternalHttpEndpoints()
    .PublishAsDockerFile();

builder.Build().Run();
