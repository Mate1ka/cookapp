var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseHttpsRedirection();
app.MapGet("/", () => new { name = "CookApp.Api" });

app.Run();

public partial class Program;
