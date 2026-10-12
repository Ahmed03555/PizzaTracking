
using  PizzaTracking.Infrastructure;
using PizzaTracking.Application;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.


#region Dependency

builder.Services.AddInfrastructureDependencyInjection(builder.Configuration);
builder.Services.addApplocation();

#endregion

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
