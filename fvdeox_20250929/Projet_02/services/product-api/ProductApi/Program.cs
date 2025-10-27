using Microsoft.EntityFrameworkCore;
using ProductApi.Data;
using ProductApi.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// Configure RabbitMQ
var rabbitConfig = new RabbitMQConfig
{
    Host = builder.Configuration["RabbitMQ:Host"] ?? "localhost",
    Username = builder.Configuration["RabbitMQ:Username"] ?? "admin",
    Password = builder.Configuration["RabbitMQ:Password"] ?? "secret",
    Port = int.Parse(builder.Configuration["RabbitMQ:Port"] ?? "5672")
};
builder.Services.AddSingleton(rabbitConfig);
builder.Services.AddSingleton<IMessagePublisher, RabbitMQPublisher>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();