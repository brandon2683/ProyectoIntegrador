using ProyectoIntegrador.ViewModels;

namespace ProyectoIntegrador.Views;

public partial class PersonasPage : ContentPage
{
    private readonly PersonasViewModel _vm;

    public PersonasPage(PersonasViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarPersonasAsync();
    }
}