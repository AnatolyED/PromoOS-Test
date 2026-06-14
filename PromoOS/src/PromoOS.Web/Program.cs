using Microsoft.EntityFrameworkCore;
using PromoOS.Web.Endpoints;
using PromoOS.Web.Infrastructure.Data;
using PromoOS.Web.Infrastructure.Options;
using PromoOS.Web.Infrastructure.Publishers;
using PromoOS.Web.Infrastructure.Publishers.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<TaskDbContext>(opt => 
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services.Configure<RabbitOptions>(builder.Configuration.GetSection("RabbitMQ"));

builder.Services.AddSingleton<RabbitPublisher>();

builder.Services.AddSingleton<IRabbitPublisher>(sp => sp.GetRequiredService<RabbitPublisher>());

builder.Services.AddHostedService(sp => sp.GetRequiredService<RabbitPublisher>());

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<TaskDbContext>();

    dbContext.Database.EnsureCreated();
}

app.MapTaskEndpoints();

app.Run();

public partial class Program { }