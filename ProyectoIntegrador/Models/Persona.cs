using System;
using System.Collections.Generic;
using System.Text;
using SQLite;

namespace ProyectoIntegrador.Models
{
    public class Persona
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Nombre { get; set; } = string.Empty;
        public string Apellido { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public int Edad { get; set; }

        // Nuevos campos
        public string? FotografiaBase64 { get; set; }
        public double Latitud { get; set; }
        public double Longitud { get; set; }
    }
}
