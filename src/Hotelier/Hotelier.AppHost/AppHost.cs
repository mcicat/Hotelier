var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.Hotelier>("hotelier");

builder.AddProject<Projects.Hotelier_Web>("hotelier-web");

builder.Build().Run();
