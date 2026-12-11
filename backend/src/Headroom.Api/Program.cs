using Headroom.Api.Hosting;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    EnvironmentName = ApiHost.IsBuildTimeDocumentGeneration ? ApiHost.DocumentGenerationEnvironment : null,
});
ApiHost.ConfigureServices(builder);

var app = builder.Build();
ApiHost.ConfigurePipeline(app);

await app.RunAsync();

/// <summary>Entry point; partial so integration tests can reference it.</summary>
public partial class Program
{
    /// <summary>Not instantiated; exists for <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>
    protected Program()
    {
    }
}
