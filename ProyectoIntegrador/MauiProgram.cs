using Microsoft.Extensions.Logging;
using ProyectoIntegrador.Converters;
using ProyectoIntegrador.Services;
using ProyectoIntegrador.ViewModels;
using ProyectoIntegrador.Views;

namespace ProyectoIntegrador
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Servicios y ViewModels
            builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddTransient<PersonasViewModel>();
            builder.Services.AddTransient<PersonasPage>();

            // Convertidores globales
            var app = builder.Build();
            Application.Current!.Resources.Add("Base64ToImageConverter", new Base64ToImageConverter());
            Application.Current.Resources.Add("InverseBoolConverter", new InverseBoolConverter());

            return app;
        }
    }
}
