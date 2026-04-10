using Microsoft.Extensions.Configuration;
using OT.Assessment.Consumer.Services;
using OT.Assessment.Data;
using OT.Assessment.Data.Messaging;
using OT.Assessment.Data.Repositories;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration(config =>
    {
        config.SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json")
            .Build();
    })
    .ConfigureServices((context, services) =>
    {
        string connectionString = context.Configuration.GetConnectionString("DatabaseConnection")
            ?? throw new InvalidOperationException("Connection string 'DatabaseConnection' is missing.");

        services
            .AddOptions<RabbitMqOptions>()
            .Bind(context.Configuration.GetSection(RabbitMqOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IDbConnectionFactory>(_ => new SqlConnectionFactory(connectionString));
        services.AddSingleton<IDatabaseInitializer>(_ => new SqlServerDatabaseInitializer(connectionString));
        services.AddSingleton<IRabbitMqConnectionFactory, RabbitMqConnectionFactory>();
        services.AddSingleton<ICasinoWagerWriteRepository, CasinoWagerWriteRepository>();
        services.AddHostedService<CasinoWagerConsumerService>();
    })
    .Build();

await host.Services.GetRequiredService<IDatabaseInitializer>().EnsureInitializedAsync();

var logger = host.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("Application started {time:yyyy-MM-dd HH:mm:ss}", DateTime.Now);

await host.RunAsync();

logger.LogInformation("Application ended {time:yyyy-MM-dd HH:mm:ss}", DateTime.Now);