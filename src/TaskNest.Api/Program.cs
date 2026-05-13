// Phase 1 stub — tam implementasyon DUR 3'te tamamlanacak
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

// WebApplicationFactory için public erişilebilir
public partial class Program { }
