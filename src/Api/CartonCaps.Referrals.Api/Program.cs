using CartonCaps.Referrals.Application.Interfaces;
using CartonCaps.Referrals.Application.UseCases;
using CartonCaps.Referrals.Infrastructure.Data;
using CartonCaps.Referrals.Infrastructure.DeepLinks;
using CartonCaps.Referrals.Infrastructure.Repositories;
using CartonCaps.Referrals.Infrastructure.UserProfiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using CartonCaps.Referrals.Infrastructure.Web.Extensions;
using CartonCaps.Referrals.Infrastructure.Web.Auth;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ReferralDbContext>(options => options.UseInMemoryDatabase(databaseName: "ReferralsDb"));

builder.Services.AddScoped<IReferralRepository, ReferralRepository>();
builder.Services.AddScoped<IDeepLinkProvider, MockDeepLinkProvider>();
builder.Services.AddScoped<IUserProfileService, MockUserProfileService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddScoped<CreateReferralUseCase>();
builder.Services.AddScoped<GetReferralsUseCase>();
builder.Services.AddScoped<TrackInstalledUseCase>();
builder.Services.AddScoped<ValidateSessionUseCase>();
builder.Services.AddScoped<CompleteReferralUseCase>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CartonCaps Referrals API",
        Version = "v1",
        Description = "API for managing referrals"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = @"JWT Authorization header using the Bearer scheme. 
                      Enter your token in the text input below.
                      Example: '12345abcdef'"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = false,
        ValidateIssuerSigningKey = false,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("a-string-secret-at-least-256-bits-long")
        )
    };
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReferralDbContext>();
    db.Database.EnsureCreated();
}


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseReferralExceptionHandling();
app.MapControllers();
app.Run();