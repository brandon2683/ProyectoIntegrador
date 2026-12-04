using Microsoft.Extensions.DependencyInjection;
using ProyectoIntegrador.Views;

namespace ProyectoIntegrador
{
    public partial class App : Application
    {
        private readonly IServiceProvider _services;

        public App(IServiceProvider services)
        {
            InitializeComponent();
            _services = services;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var page = _services.GetRequiredService<PersonasPage>();
            return new Window(new NavigationPage(page));
        }
    }
}