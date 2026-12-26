using Microsoft.EntityFrameworkCore;
using Serilog;
using TaskSync.Domain.User;
using TaskSync.Domain.Project;
using TaskSync.Domain.Ticket;
using TaskSync.Infrastructure;
using TaskSync.Infrastructure.Repositories;
using TaskSync.Infrastructure.Services;

using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;

using FluentValidation;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.OpenApi.Models;

using TaskSync.Auth.Auth0;
using TaskSync.Domain.Project.CreateProject;
using TaskSync.Domain.Project.QueryProject;
using TaskSync.Domain.Sprint;
using TaskSync.Extensions;
using TaskSync.Infrastructure.Entities;
using Microsoft.AspNetCore.Authentication;

using TaskSync.BackgroundTasks;
using TaskSync.Domain.Email;
using TaskSync.Domain.Onboarding.StartOnboarding;
using TaskSync.Domain.Workspace;
using TaskSync.Hooks;
using TaskSync.Infrastructure.Email;
using TaskSync.Infrastructure.Onboarding;

var configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json")
    .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", true)
    .AddEnvironmentVariables()
    .Build();

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(configuration)
    .CreateLogger();

try
{
    Log.Information("Starting service.");

    var builder = WebApplication.CreateBuilder(args);

    ////////////////////////////////////////////////////////////////
    // start: dependency injection
    // Add services to the container.

    builder.Services.AddControllersWithViews();
    builder.Services.AddSwaggerGen(opt =>
        {
            opt.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                In = ParameterLocation.Header,
                Description = "Please enter token",
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                BearerFormat = "JWT",
                Scheme = "bearer"
            });
            
            opt.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type=ReferenceType.SecurityScheme,
                            Id="Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });

    builder.Services
    .AddIdentityApiEndpoints<UserEntity>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<DatabaseContext>();
    builder.Services.AddHealthChecks();

    builder.Services.AddTransient<IClaimsTransformation, RoleClaimsTransformation>();

    builder.Services.AddScoped<IProjectRepository, ProjectRepository>();

    builder.Services.AddScoped<ITicketRepository, TicketRepository>();
    builder.Services.AddScoped<ISprintRepository, SprintRepository>();
    
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IWorkspaceRepository, WorkspaceRepository>();

    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

    builder.Services.AddScoped<IPasswordHasher<UserEntity>, PasswordHasher<UserEntity>>();
    builder.Services.AddScoped<IEmailVerificationCodeRepository, EmailVerificationCodeRepository>();
    
    builder.Services.AddValidatorsFromAssemblyContaining<CreateProjectCommandValidator>();
    builder.Services.AddCommandHandlersFromAssemblyContaining<QueryProjectCommandHandler>();
    
    builder.Services.AddAuth0();

    builder.Services.AddDbContext<DatabaseContext>(
        o => o.UseNpgsql(configuration.GetConnectionString("db"))
            //.LogTo(Console.WriteLine,  LogLevel.Information)
    );

    builder.Services.AddHttpContextAccessor();
    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "DynamicAuthSchemeSelector";
            options.DefaultChallengeScheme = "DynamicAuthSchemeSelector";
        })
        .AddJwtBearer(AuthSchemeNameService.AuthSchemeNameAuth0, options =>
        {
            options.Authority = configuration["Auth:Authority"];
            options.Audience = configuration["Auth:Audience"];
            options.MetadataAddress = configuration["Auth:MetadataAddress"]!;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                NameClaimType = ClaimTypes.NameIdentifier,
                ValidateIssuer = true,
                ValidateLifetime = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = configuration["Auth:ValidIssuer"]
            };

            if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
            {
                options.RequireHttpsMetadata = false; // Allow HTTP in development
            }
        })
        .AddPolicyScheme("DynamicAuthSchemeSelector", "DynamicAuthSchemeSelector", options =>
        {
            options.ForwardDefaultSelector = context =>
            {
                Log.Debug("Dynamically forward to auth scheme based on the request...");
                return AuthSchemeNameService.GetAuthSchemeNameByRequest(context, configuration);
            };
        });

    builder.Services.AddAuthorization(options =>
    {
        var authPolicy = new AuthorizationPolicyBuilder( "DynamicAuthSchemeSelector")
            .RequireAuthenticatedUser()
            .Build();
        
        options.DefaultPolicy = authPolicy;
    });
    
    var useDummy = builder.Configuration.GetValue<bool>("Email:UseDummy", true);
    if (useDummy)
    {
        builder.Services.AddScoped<IEmailSender, DummyEmailSender>();
    }
    else
    {
        // Later, add here actual email sender service
    }
    
    builder.Services.AddHostedService<EmailVerificationCodeCleanupBackgroundService>();
    
    // end: dependency injection
    ////////////////////////////////////////////////////////////////

    var app = builder.Build();

    // Configure the HTTP request pipeline.
    if (!app.Environment.IsDevelopment())
    {
        // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
        app.UseHsts();
    }

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
        app.ApplyMigrations();
    }

    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHealthChecks("/health");
    
    app.MapControllerRoute(
        name: "default",
        pattern: "{controller}/{action=Index}/{id?}");

    // Keep ASP.NET Core Identity endpoints, but disconnect /register because the app provides a custom register endpoint
    app.MapIdentityApi<UserEntity>()
        .AddEndpointFilter(async (context, next) =>
            context.HttpContext.Request.Path.StartsWithSegments("/register")
                ? Results.NotFound()
                : await next(context));
    
    app.UseExceptionHandler(
        exceptionHandlerApp => exceptionHandlerApp.Run(
            async context => await Results.Problem().ExecuteAsync(context)
        )
    );

    app.Run();
}
catch (Exception e)
{
    Log.Fatal(e, "Application terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}

// This line of code is needed to enable integration tests
public partial class Program { }