//==============================================================================  
/// MIT License  
///  
/// Copyright (c) 2023 Rockwell Automation, Inc.  
///  
/// Permission is hereby granted, free of charge, to any person obtaining a copy  
/// of this software and associated documentation files (the "Software"), to deal  
/// in the Software without restriction, including without limitation the rights  
/// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell  
/// copies of the Software, and to permit persons to whom the Software is  
/// furnished to do so, subject to the following conditions:  
///  
/// The above copyright notice and this permission notice shall be included in all  
/// copies or substantial portions of the Software.  
///  
/// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR  
/// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,  
/// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE  
/// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER  
/// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,  
/// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE  
/// SOFTWARE.  
///  
//==============================================================================

using Microsoft.Extensions.FileProviders;
using PackageFeedServer.Packages;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using PackageFeedServer.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers().AddJsonOptions( o => {
    o.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
});

// Configure Data Protection for distributed scenarios
builder.Services.AddDataProtection();

#region Authentication
// Configure Authentication Settings
var authSettings = builder.Configuration.GetSection("Authentication").Get<AuthenticationSettings>() ?? new AuthenticationSettings();
builder.Services.Configure<AuthenticationSettings>(builder.Configuration.GetSection("Authentication"));

var authMode = authSettings.Mode?.ToLower() ?? "oauth";

if (authMode == "basic") {
    // Basic authentication with database
    var connectionString = authSettings.Basic?.ConnectionString ?? "Data Source=auth.db";
    
    builder.Services.AddDbContext<AuthDbContext>(options =>
        options.UseSqlite(connectionString));
    
    builder.Services.AddScoped<IAuthService, BasicAuthService>();
    
    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options => {
            options.Cookie.Name = "authcookie";
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.HttpOnly = true;
            options.Cookie.IsEssential = true;
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
            options.SlidingExpiration = true;
            
            // Return 401 Unauthorized instead of redirecting to login page
            options.Events.OnRedirectToLogin = context => {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            
            options.Events.OnRedirectToAccessDenied = context => {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
} else {
    // OAuth authentication
    builder.Services.AddAuthentication(options => {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = "Google";
    })
    .AddCookie(options => {
        options.Cookie.Name = "authcookie";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.HttpOnly = true;
        options.Cookie.IsEssential = true;
        
        // Return 401 Unauthorized instead of redirecting to login page
        options.Events.OnRedirectToLogin = context => {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        
        options.Events.OnRedirectToAccessDenied = context => {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    })
    .AddGoogle(options => {
        var googleConfig = authSettings.OAuth?.Google;
        options.ClientId = googleConfig?.ClientId ?? "";
        options.ClientSecret = googleConfig?.ClientSecret ?? "";
        options.SaveTokens = true;
        options.CallbackPath = "/signin-google";
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    })
    .AddMicrosoftAccount(options => {
        var msConfig = authSettings.OAuth?.Microsoft;
        options.ClientId = msConfig?.ClientId ?? "";
        options.ClientSecret = msConfig?.ClientSecret ?? "";
        options.SaveTokens = true;
        options.CallbackPath = "/signin-microsoft";
        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
        options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
}
#endregion

builder.Services.AddAuthorization();

builder.Services.AddOpenApi();
builder.Services.AddSingleton<IPackageFeedService, PackageFeedService>();

builder.Logging.AddConsole();

var app = builder.Build();

// Initialize database for basic auth if needed
if (authMode == "basic") {
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
    dbContext.Database.EnsureCreated();
    
    // Ensure default user exists
    var defaultUserConfig = authSettings.Basic?.DefaultUser;
    if (defaultUserConfig != null && !string.IsNullOrEmpty(defaultUserConfig.Username)) {
        var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var existingUser = await authService.GetUserByUsernameAsync(defaultUserConfig.Username);
        
        if (existingUser == null) {
            var created = await authService.CreateUserAsync(defaultUserConfig.Username, defaultUserConfig.Password);
            if (created) {
                app.Logger.LogInformation("created user '{Username}'", defaultUserConfig.Username);
            } else {
                app.Logger.LogWarning("failed to create user '{Username}'", defaultUserConfig.Username);
            }
        } else {
            app.Logger.LogInformation("user '{Username}' already exists", defaultUserConfig.Username);
        }
    }
}

if (app.Environment.IsDevelopment()) {
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// Serve static files from wwwroot
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

var feedService = app.Services.GetRequiredService<IPackageFeedService>();

// WARNING!!!!!
// This exposes all files in the package feed directory.
app.UseStaticFiles(new StaticFileOptions {
    FileProvider = new PhysicalFileProvider(feedService.PackageFeedDirectory),
    RequestPath = "/documentation"
});

//app.Use(async (context, next) => {
//    context.Request.EnableBuffering(); // Allow rereading the body
//    using var reader = new StreamReader(context.Request.Body, leaveOpen: true);
//    var body = await reader.ReadToEndAsync();
//    context.Request.Body.Position = 0; // Reset for the next middleware

//    Console.WriteLine(context.Request.GetDisplayUrl());

//    if (!string.IsNullOrWhiteSpace(body)) {
//        Console.WriteLine($"Incoming JSON: {body}");
//    }

//    await next();
//});

await app.RunAsync();
