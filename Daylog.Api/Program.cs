using System.Text.Encodings.Web;
using Daylog.Core;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<ILogStore>(_ => new JsonLogStore(ResolveFile(builder.Configuration)));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();

static string ResolveFile(IConfiguration configuration)
{
    var configured = configuration["Daylog:File"];
    if (!string.IsNullOrWhiteSpace(configured))
        return Path.GetFullPath(configured);

    return LogPaths.Resolve();
}
