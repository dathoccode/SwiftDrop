using Scalar.AspNetCore;
using SwiftDrop.Api.Extensions;
using SwiftDrop.Api.Infrastructure;
using SwiftDrop.SharedKernel.Primitives;
using SwiftDrop.SharedKernel.Time;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// 1. Đăng ký các dịch vụ (Dependency Injection)
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();

var app = builder.Build();

app.MapDefaultEndpoints();

app.UseExceptionHandler();

// 2. Cấu hình đường ống xử lý HTTP request (Middleware Pipeline)
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("SwiftDrop API")
            .WithTheme(ScalarTheme.BluePlanet);
    });

    app.MapGet("/api/v1/system/test-error/{mode}", (string mode) =>
    {
        return mode.ToLowerInvariant() switch
        {
            "notfound" => Result.Failure(
                Error.NotFound("Order.NotFound", "Không tìm thấy đơn hàng #123."))
                .ToProblemDetails(),
            "conflict" => Result.Failure(
                Error.Conflict("Dispatch.AlreadyClaimed", "Đơn hàng đã có tài xế khác nhận trước."))
                .ToProblemDetails(),
            "crash" => throw new InvalidOperationException("Giả lập lỗi crash bất ngờ!"),
            _ => Results.Ok(new { Message = "Hãy thử mode: notfound, conflict, hoặc crash" })
        };
    })
    .WithName("TestErrorHandling")
    .WithTags("System");
}

app.UseHttpsRedirection();

// 3. API đầu tiên của SwiftDrop
app.MapGet("/api/v1/system/info", (IDateTimeProvider clock, IHostEnvironment env) =>
    Results.Ok(new
    {
        Service = "SwiftDrop.Api",
        Environment = env.EnvironmentName,
        UtcNow = clock.UtcNow
    }))
    .WithName("GetSystemInfo")
    .WithTags("System");

app.Run();

public partial class Program;