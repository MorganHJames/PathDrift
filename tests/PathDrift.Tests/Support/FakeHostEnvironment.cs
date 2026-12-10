using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace PathDrift.Tests.Support;

/// <summary>Minimal host environment for constructing services outside a running app.</summary>
internal sealed class FakeHostEnvironment : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Testing";

    public string ApplicationName { get; set; } = "PathDrift.Tests";

    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;

    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
