using PulseWatch.Application;
using PulseWatch.Infrastructure;
using PulseWatch.ML;
using PulseWatch.Worker;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = Host.CreateApplicationBuilder(args);
    builder.Configuration.AddJsonFile(
        $"appsettings.{builder.Environment.EnvironmentName}.local.json",
        optional: true,
        reloadOnChange: true);

    builder.Services.AddSerilog((services, configuration) => configuration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    builder.Services.AddApplication(builder.Configuration);
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddMachineLearning(builder.Configuration);
    builder.Services.AddHostedService<Worker>();
    builder.Services.AddHostedService<ModelTrainingHostedService>();

    var host = builder.Build();
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "PulseWatch Worker terminated unexpectedly.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}
