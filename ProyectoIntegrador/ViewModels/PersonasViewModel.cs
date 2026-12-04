using ProyectoIntegrador.Models;
using ProyectoIntegrador.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows.Input;

namespace ProyectoIntegrador.ViewModels
{
    public class PersonasViewModel : BaseViewModel
    {
        private readonly DatabaseService _db;

        public ObservableCollection<Persona> Personas { get; } = new();

        // ---- Campos del formulario ----
        private string _nombre = string.Empty;
        public string Nombre { get => _nombre; set => SetProperty(ref _nombre, value); }

        private string _apellido = string.Empty;
        public string Apellido { get => _apellido; set => SetProperty(ref _apellido, value); }

        private string _correo = string.Empty;
        public string Correo { get => _correo; set => SetProperty(ref _correo, value); }

        private string _edad = string.Empty;
        public string Edad { get => _edad; set => SetProperty(ref _edad, value); }

        private ImageSource? _fotoPreview;
        public ImageSource? FotoPreview { get => _fotoPreview; set => SetProperty(ref _fotoPreview, value); }

        private string? _fotoBase64;
        public string? FotoBase64 { get => _fotoBase64; set => SetProperty(ref _fotoBase64, value); }

        private double _latitud;
        public double Latitud { get => _latitud; set => SetProperty(ref _latitud, value); }

        private double _longitud;
        public double Longitud { get => _longitud; set => SetProperty(ref _longitud, value); }

        private string _ubicacionTexto = "Ubicación no obtenida";
        public string UbicacionTexto { get => _ubicacionTexto; set => SetProperty(ref _ubicacionTexto, value); }

        private bool _isBusy;
        public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

        // ---- Comandos ----
        public ICommand TomarFotoCommand { get; }
        public ICommand ElegirFotoCommand { get; }
        public ICommand ObtenerUbicacionCommand { get; }
        public ICommand GuardarCommand { get; }
        public ICommand AbrirMapaCommand { get; }
        public ICommand EliminarCommand { get; }

        public PersonasViewModel(DatabaseService db)
        {
            _db = db;

            TomarFotoCommand = new Command(async () => await TomarFotoAsync());
            ElegirFotoCommand = new Command(async () => await ElegirFotoAsync());
            ObtenerUbicacionCommand = new Command(async () => await ObtenerUbicacionAsync());
            GuardarCommand = new Command(async () => await GuardarAsync());
            AbrirMapaCommand = new Command<Persona>(async (p) => await AbrirMapaAsync(p));
            EliminarCommand = new Command<Persona>(async (p) => await EliminarAsync(p));
        }

        public async Task CargarPersonasAsync()
        {
            try
            {
                IsBusy = true;
                var lista = await _db.GetPersonasAsync();
                Personas.Clear();
                foreach (var p in lista) Personas.Add(p);
            }
            finally { IsBusy = false; }
        }

        // ---- Permisos ----
        private async Task<bool> SolicitarPermisosAsync(bool requiereCamara)
        {
            if (requiereCamara)
            {
                var statusCamara = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (statusCamara != PermissionStatus.Granted)
                    statusCamara = await Permissions.RequestAsync<Permissions.Camera>();

                if (statusCamara != PermissionStatus.Granted)
                {
                    await Application.Current!.MainPage!.DisplayAlertAsync(
                        "Permiso denegado",
                        "Se necesita acceso a la cámara para tomar la fotografía.", "OK");
                    return false;
                }
            }

            var statusUbi = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (statusUbi != PermissionStatus.Granted)
                statusUbi = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

            if (statusUbi != PermissionStatus.Granted)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync(
                    "Permiso denegado",
                    "Se necesita acceso a la ubicación para guardar el registro.", "OK");
                return false;
            }

            return true;
        }

        // ---- Foto ----
        private async Task TomarFotoAsync()
        {
            if (!await SolicitarPermisosAsync(requiereCamara: true)) return;

            try
            {
                if (!MediaPicker.Default.IsCaptureSupported)
                {
                    await Application.Current!.MainPage!.DisplayAlertAsync("Aviso", "La cámara no está disponible.", "OK");
                    return;
                }

                var photo = await MediaPicker.Default.CapturePhotoAsync();
                if (photo is null) return;

                await ProcesarFotoAsync(photo);
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Error", ex.Message, "OK");
            }
        }

        private async Task ElegirFotoAsync()
        {
            try
            {
                var photo = await MediaPicker.Default.PickPhotoAsync();
                if (photo is null) return;

                await ProcesarFotoAsync(photo);
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Error", ex.Message, "OK");
            }
        }

        private async Task ProcesarFotoAsync(FileResult photo)
        {
            using var sourceStream = await photo.OpenReadAsync();
            using var memoryStream = new MemoryStream();
            await sourceStream.CopyToAsync(memoryStream);
            var bytes = memoryStream.ToArray();

            FotoBase64 = Convert.ToBase64String(bytes);
            FotoPreview = ImageSource.FromStream(() => new MemoryStream(bytes));
        }

        // ---- Ubicación ----
        private async Task ObtenerUbicacionAsync()
        {
            if (!await SolicitarPermisosAsync(requiereCamara: false)) return;

            try
            {
                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
                var location = await Geolocation.Default.GetLocationAsync(request);

                if (location is null)
                {
                    UbicacionTexto = "No se pudo obtener la ubicación";
                    return;
                }

                Latitud = location.Latitude;
                Longitud = location.Longitude;
                UbicacionTexto = $"Lat: {Latitud:F5}  |  Lon: {Longitud:F5}";
            }
            catch (Exception ex)
            {
                UbicacionTexto = "Error al obtener ubicación";
                await Application.Current!.MainPage!.DisplayAlertAsync("Error", ex.Message, "OK");
            }
        }

        // ---- Guardar ----
        private async Task GuardarAsync()
        {
            // Validaciones del formulario
            if (string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Apellido))
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Validación", "Nombre y Apellido son obligatorios.", "OK");
                return;
            }

            if (!int.TryParse(Edad, out var edad) || edad <= 0 || edad > 120)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Validación", "Edad debe ser un número entre 1 y 120.", "OK");
                return;
            }

            if (string.IsNullOrWhiteSpace(Correo) || !Correo.Contains('@'))
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Validación", "Correo inválido.", "OK");
                return;
            }

            if (string.IsNullOrEmpty(FotoBase64))
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Validación", "Debe tomar o seleccionar una fotografía.", "OK");
                return;
            }

            if (Latitud == 0 && Longitud == 0)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Validación", "Debe obtener la ubicación antes de guardar.", "OK");
                return;
            }

            try
            {
                IsBusy = true;
                var persona = new Persona
                {
                    Nombre = Nombre.Trim(),
                    Apellido = Apellido.Trim(),
                    Correo = Correo.Trim(),
                    Edad = edad,
                    FotografiaBase64 = FotoBase64,
                    Latitud = Latitud,
                    Longitud = Longitud
                };

                await _db.SavePersonaAsync(persona);
                await CargarPersonasAsync();
                LimpiarFormulario();

                await Application.Current!.MainPage!.DisplayAlertAsync("Éxito", "Persona registrada correctamente.", "OK");
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Error", ex.Message, "OK");
            }
            finally { IsBusy = false; }
        }

        private void LimpiarFormulario()
        {
            Nombre = string.Empty;
            Apellido = string.Empty;
            Correo = string.Empty;
            Edad = string.Empty;
            FotoBase64 = null;
            FotoPreview = null;
            Latitud = 0;
            Longitud = 0;
            UbicacionTexto = "Ubicación no obtenida";
        }

        // ---- Mapa ----
        private async Task AbrirMapaAsync(Persona persona)
        {
            if (persona.Latitud == 0 && persona.Longitud == 0)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Aviso", "Esta persona no tiene ubicación registrada.", "OK");
                return;
            }

            var location = new Location(persona.Latitud, persona.Longitud);
            var options = new MapLaunchOptions
            {
                Name = $"{persona.Nombre} {persona.Apellido}",
                NavigationMode = NavigationMode.None
            };

            try
            {
                await Map.Default.OpenAsync(location, options);
            }
            catch (Exception ex)
            {
                await Application.Current!.MainPage!.DisplayAlertAsync("Error", $"No se pudo abrir el mapa: {ex.Message}", "OK");
            }
        }

        private async Task EliminarAsync(Persona persona)
        {
            bool confirm = await Application.Current!.MainPage!.DisplayAlertAsync(
                "Confirmar", $"¿Eliminar a {persona.Nombre}?", "Sí", "No");
            if (!confirm) return;

            await _db.DeletePersonaAsync(persona);
            Personas.Remove(persona);
        }
    }
}
