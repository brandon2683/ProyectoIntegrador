using ProyectoIntegrador.Models;
using System;
using System.Collections.Generic;
using System.Text;
using SQLite;

namespace ProyectoIntegrador.Services
{
    public class DatabaseService
    {
        private SQLiteAsyncConnection? _database;
        private readonly string _dbPath;

        public DatabaseService()
        {
            _dbPath = Path.Combine(FileSystem.AppDataDirectory, "personas.db3");
        }

        private async Task InitAsync()
        {
            if (_database is not null) return;
            _database = new SQLiteAsyncConnection(_dbPath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);
            await _database.CreateTableAsync<Persona>();
        }

        public async Task<List<Persona>> GetPersonasAsync()
        {
            await InitAsync();
            return await _database!.Table<Persona>().ToListAsync();
        }

        public async Task<int> SavePersonaAsync(Persona persona)
        {
            await InitAsync();
            if (persona.Id != 0)
                return await _database!.UpdateAsync(persona);
            return await _database!.InsertAsync(persona);
        }

        public async Task<int> DeletePersonaAsync(Persona persona)
        {
            await InitAsync();
            return await _database!.DeleteAsync(persona);
        }
    }
}
