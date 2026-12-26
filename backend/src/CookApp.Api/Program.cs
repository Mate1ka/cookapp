using CookApp.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddPostgres(builder.Configuration.GetConnectionString("CookApp"));

var app = builder.Build();

app.UseHttpsRedirection();
app.MapGet("/", () => new { name = "CookApp.Api" });

app.Run();

public partial class Program;
