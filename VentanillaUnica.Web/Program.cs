using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using VentanillaUnica.Application.Interfaces;
using VentanillaUnica.Application.Mappings;
using VentanillaUnica.Application.Services;
using VentanillaUnica.Application.Validators;
using VentanillaUnica.Domain.Entities;
using VentanillaUnica.Infrastructure.Data;
using VentanillaUnica.Infrastructure.Interceptors;
using VentanillaUnica.Infrastructure.Services;
using FluentValidation;
using FluentValidation.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Serilog Configuration
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .WriteTo.Console()
    .WriteTo.File(
        path: "logs/ventanilla-.txt",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30
    )
    .CreateLogger();

builder.Host.UseSerilog();

// 2. Database & Identity
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuditInterceptor>();

builder.Services.AddDbContext<VentanillaDbContext>((sp, options) => {
    var interceptor = sp.GetRequiredService<AuditInterceptor>();
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
           .AddInterceptors(interceptor);
});

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options => {
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 8;
})
.AddEntityFrameworkStores<VentanillaDbContext>()
.AddDefaultTokenProviders()
.AddClaimsPrincipalFactory<VentanillaUnica.Infrastructure.Identity.ApplicationUserClaimsPrincipalFactory>();

// 3. Hangfire
builder.Services.AddHangfire(configuration => configuration
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseSqlServerStorage(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddHangfireServer(options => {
    options.WorkerCount = builder.Configuration.GetValue<int>("Hangfire:WorkerCount");
    options.Queues = builder.Configuration.GetSection("Hangfire:Queues").Get<string[]>() ?? new[] { "default" };
});

// 4. Services Injection
builder.Services.AddScoped<IRadicacionService, RadicacionService>();
builder.Services.AddScoped<IStorageService, StorageService>();
builder.Services.AddScoped<IStickerService, StickerService>();
builder.Services.AddScoped<EstadoRadicadoService>();
builder.Services.AddScoped<IRadicadoSalienteService, RadicadoSalienteService>();
builder.Services.AddTransient<IEmailService, EmailService>();
builder.Services.AddScoped<IDigitalSignatureService, DigitalSignatureService>();

builder.Services.AddAutoMapper(typeof(MappingProfile));
builder.Services.AddValidatorsFromAssemblyContaining<RadicadoEntranteValidator>();
builder.Services.AddFluentValidationAutoValidation();

// 5. MVC
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireDashboard(builder.Configuration["Hangfire:DashboardPath"] ?? "/hangfire", new DashboardOptions
{
    Authorization = new [] { new VentanillaUnica.Web.Filters.HangfireAuthorizationFilter() }
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
