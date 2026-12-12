using ms.employees.api.Extensions;
using ms.employees.application.Extensions;
using ms.employees.infraestucture.Extensions;
using Steeltoe.Configuration.ConfigServer;

var builder = WebApplication.CreateBuilder(args);

builder.AddConfigServer();

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddOptions<SettingsOptions>().Bind(builder.Configuration);
builder.Services.AddOptions<ConnectionStrings>().Bind(builder.Configuration.GetSection(nameof(ConnectionStrings)));
builder.Services.AddDataBaseExtension();
builder.Services.AddComunicationsSettings();
builder.Services.UseAuthenticationBearer();
builder.Services.AddSwaggerOpenApi();
builder.Services.AddExceptionHandler<UsersServiceUnavailableExceptionHandler>();
builder.Services.AddProblemDetails();
var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
});

app.MapOpenApi();
app.UseSwaggerUI(c => c.SwaggerEndpoint("../swagger/v1/swagger.json", "Employees Attendance API v1"));

app.UseHttpsRedirection();

app.Run();
