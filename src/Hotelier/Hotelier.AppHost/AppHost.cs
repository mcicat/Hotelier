using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres");
var roomOccupancyDb = postgres.AddDatabase("roomoccupancy");

var migrator = builder.AddProject<Projects.Hotelier_Migrator>("migrator")
    .WithReference(roomOccupancyDb)
    .WaitFor(roomOccupancyDb);

builder.AddProject<Projects.Hotelier>("hotelier")
    .WithReference(roomOccupancyDb)
    .WaitFor(migrator);

builder.AddProject<Projects.Hotelier_Web>("hotelier-web")
    .WithReference(roomOccupancyDb)
    .WaitFor(migrator);

builder.Build().Run();
