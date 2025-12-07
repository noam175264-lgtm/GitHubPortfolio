using GitHubPortfolio.Services.Configuration;
using GitHubPortfolio.Services.Interfaces;
using GitHubPortfolio.Services.Implementations; // נשמר עבור GitHubService
using Scrutor;
using GitHubPortfolio.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<GitHubOptions>(
    builder.Configuration.GetSection(GitHubOptions.GitHubOptionsSection));

builder.Services.AddMemoryCache();
builder.Services.AddScoped<GitHubPortfolio.Services.Implementations.GitHubService>();
builder.Services.AddScoped<IGitHubService, GitHubPortfolio.Services.Implementations.GitHubService>()
    .Decorate<IGitHubService, CachingGitHubServiceDecorator>();



// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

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
