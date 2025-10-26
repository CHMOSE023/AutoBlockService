using AutoBlockService;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "AutoBlockService";
});

builder.Services.Configure<AutoBlockConfig>(builder.Configuration.GetSection("AutoBlockService"));
builder.Services.AddHostedService<Worker>();

IHost host = builder.Build();
host.Run();