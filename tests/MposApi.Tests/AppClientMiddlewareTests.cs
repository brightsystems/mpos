using System.Text;
using MposApi.Api.Middleware;
using MposApi.Application.Options;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MposApi.Tests;

public class AppClientMiddlewareTests
{
    private static readonly List<ClientAppOptions> Apps =
    [
        new()
        {
            Id = "web-admin",
            Name = "Web",
            Secret = "dev-web-admin-secret-change-me",
            AllowedOrigins = ["http://localhost:4200"],
        },
    ];

    [Fact]
    public async Task InvokeAsync_AllowsValidCredentials()
    {
        var context = CreateContext("/api/v1/organizations", isDevelopment: true);
        context.Request.Headers[AppClientMiddleware.AppIdHeader] = "web-admin";
        context.Request.Headers[AppClientMiddleware.AppSecretHeader] = "dev-web-admin-secret-change-me";

        var called = false;
        var middleware = new AppClientMiddleware(
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            },
            Options.Create(Apps));

        await middleware.InvokeAsync(context);

        Assert.True(called);
        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode == 0 ? 200 : context.Response.StatusCode);
        Assert.Equal("web-admin", context.Items["ClientAppId"]);
    }

    [Fact]
    public async Task InvokeAsync_RejectsMissingCredentials()
    {
        var context = CreateContext("/api/v1/organizations", isDevelopment: true);
        var middleware = new AppClientMiddleware(_ => Task.CompletedTask, Options.Create(Apps));

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8);
        var body = await reader.ReadToEndAsync();
        Assert.Contains("Missing app credentials", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvokeAsync_RejectsInvalidSecret()
    {
        var context = CreateContext("/api/v1/organizations", isDevelopment: true);
        context.Request.Headers[AppClientMiddleware.AppIdHeader] = "web-admin";
        context.Request.Headers[AppClientMiddleware.AppSecretHeader] = "wrong-secret";
        var middleware = new AppClientMiddleware(_ => Task.CompletedTask, Options.Create(Apps));

        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status401Unauthorized, context.Response.StatusCode);
    }

    [Fact]
    public async Task InvokeAsync_ExemptsPaymentWebhooks()
    {
        var context = CreateContext("/api/v1/webhooks/telebirr", isDevelopment: false);
        var called = false;
        var middleware = new AppClientMiddleware(
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            },
            Options.Create(Apps));

        await middleware.InvokeAsync(context);

        Assert.True(called);
    }

    [Fact]
    public async Task InvokeAsync_ExemptsDevToolsOnlyInDevelopment()
    {
        var prodContext = CreateContext("/api/v1/dev/seed-info", isDevelopment: false);
        var prodMiddleware = new AppClientMiddleware(_ => Task.CompletedTask, Options.Create(Apps));
        await prodMiddleware.InvokeAsync(prodContext);
        Assert.Equal(StatusCodes.Status401Unauthorized, prodContext.Response.StatusCode);

        var devContext = CreateContext("/api/v1/dev/seed-info", isDevelopment: true);
        var called = false;
        var devMiddleware = new AppClientMiddleware(
            _ =>
            {
                called = true;
                return Task.CompletedTask;
            },
            Options.Create(Apps));
        await devMiddleware.InvokeAsync(devContext);
        Assert.True(called);
    }

    private static DefaultHttpContext CreateContext(string path, bool isDevelopment)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new TestHostEnvironment(isDevelopment));
        var provider = services.BuildServiceProvider();

        var context = new DefaultHttpContext
        {
            RequestServices = provider,
            Response = { Body = new MemoryStream() },
        };
        context.Request.Path = path;
        context.Request.Method = "GET";
        return context;
    }

    private sealed class TestHostEnvironment(bool isDevelopment) : IHostEnvironment, IWebHostEnvironment
    {
        public string EnvironmentName { get; set; } = isDevelopment ? Environments.Development : Environments.Production;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
