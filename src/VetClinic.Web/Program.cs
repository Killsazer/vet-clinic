using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetClinic.Web.Data;
using VetClinic.Web.Infrastructure;
using VetClinic.Web.Repositories;
using VetClinic.Web.Services;

namespace VetClinic.Web;

public class Program
{
    public const string UiTestEnvironment = "UITest";

    public static void Main(string[] args) => BuildApp(new WebApplicationOptions { Args = args }).Run();

    public static WebApplication BuildApp(WebApplicationOptions options)
    {
        var builder = WebApplication.CreateBuilder(options);
        var services = builder.Services;
        var isUiTest = builder.Environment.IsEnvironment(UiTestEnvironment);

        services.AddControllersWithViews(mvc =>
            {
                var messages = mvc.ModelBindingMessageProvider;
                messages.SetValueIsInvalidAccessor(value => $"Значення «{value}» некоректне.");
                messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"Значення «{value}» некоректне.");
                messages.SetValueMustNotBeNullAccessor(_ => "Поле не може бути порожнім.");
                messages.SetMissingBindRequiredValueAccessor(_ => "Поле не може бути порожнім.");
                messages.SetUnknownValueIsInvalidAccessor(_ => "Некоректне значення.");
                messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Значення «{value}» некоректне.");
                messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Некоректне значення.");
                messages.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом.");
                messages.SetValueMustBeANumberAccessor(_ => "Значення має бути числом.");
                messages.SetMissingKeyOrValueAccessor(() => "Значення обов'язкове.");
                messages.SetMissingRequestBodyRequiredValueAccessor(() => "Порожній запит.");
            })
            .AddViewOptions(o => o.HtmlHelperOptions.ClientValidationEnabled = false)
            .AddApplicationPart(typeof(Program).Assembly);

        // Render Cyrillic as-is instead of HTML entities.
        services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

        var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=vetclinic.db";
        services.AddDbContext<VetClinicDbContext>(o => o.UseSqlite(connectionString));

        var fixedNow = builder.Configuration["Clock:FixedNow"];
        if (!string.IsNullOrWhiteSpace(fixedNow))
        {
            var clinicNow = DateTime.ParseExact(fixedNow, "yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
            var clock = new FixedTimeProvider(clinicNow);
            services.AddSingleton(clock);
            services.AddSingleton<TimeProvider>(clock);
        }
        else
        {
            services.AddSingleton(TimeProvider.System);
        }

        if (isUiTest)
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        }

        services.AddScoped<IOwnerRepository, EfOwnerRepository>();
        services.AddScoped<IPetRepository, EfPetRepository>();
        services.AddScoped<IVeterinarianRepository, EfVeterinarianRepository>();
        services.AddScoped<IAppointmentRepository, EfAppointmentRepository>();
        services.AddScoped<IVaccinationRepository, EfVaccinationRepository>();
        services.AddScoped<IMedicationRepository, EfMedicationRepository>();

        services.AddSingleton<IPricingService, PricingService>();
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IDosageService, DosageService>();
        services.AddScoped<IVaccinationService, VaccinationService>();
        services.AddScoped<IOwnerService, OwnerService>();
        services.AddScoped<IPetService, PetService>();
        services.AddScoped<IDashboardService, DashboardService>();

        var app = builder.Build();

        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<VetClinicDbContext>();
            db.Database.EnsureCreated();
            DbSeeder.Seed(db);
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
        }

        if (app.Environment.IsProduction())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
        app.UseStaticFiles();

        var culture = new CultureInfo("uk-UA");
        var localization = new RequestLocalizationOptions
        {
            DefaultRequestCulture = new RequestCulture(culture),
            SupportedCultures = [culture],
            SupportedUICultures = [culture]
        };
        localization.RequestCultureProviders.Clear();
        app.UseRequestLocalization(localization);

        app.UseRouting();

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}");

        return app;
    }
}
