using Yarp.ReverseProxy;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseWebSockets();                 // passthrough WS/SSE
app.MapGet("/", () => Results.Ok(new { status = "ok" }));
app.MapReverseProxy();

app.Run();
