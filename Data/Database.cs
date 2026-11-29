using Microsoft.Data.Sqlite;

public class Database
{
    private readonly string _connectionString;

    public string RutaBaseDatos { get; }

    public Database()
    {
        RutaBaseDatos = ObtenerRutaBaseDatos();
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = RutaBaseDatos,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        }.ToString();
    }

    public SqliteConnection GetConnection()
    {
        var connection = new SqliteConnection(_connectionString);

        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Initialize()
    {
        using var connection = GetConnection();

        var sentencias = new[]
        {
            """
            CREATE TABLE IF NOT EXISTS libros (
                id INTEGER PRIMARY KEY,
                isbn TEXT NOT NULL UNIQUE,
                titulo TEXT NOT NULL CHECK(length(trim(titulo)) > 0),
                autor TEXT NOT NULL CHECK(length(trim(autor)) > 0),
                categoria TEXT NOT NULL DEFAULT '',
                anio INTEGER NOT NULL CHECK(anio > 0),
                disponible INTEGER NOT NULL DEFAULT 1 CHECK(disponible IN (0, 1))
            ) STRICT;
            """,
            """
            CREATE TABLE IF NOT EXISTS usuarios (
                id INTEGER PRIMARY KEY,
                documento TEXT NOT NULL UNIQUE,
                nombre TEXT NOT NULL CHECK(length(trim(nombre)) > 0),
                apellido TEXT NOT NULL DEFAULT '',
                edad INTEGER NOT NULL DEFAULT 0 CHECK(edad BETWEEN 0 AND 120),
                telefono TEXT NOT NULL DEFAULT '',
                activo INTEGER NOT NULL DEFAULT 1 CHECK(activo IN (0, 1))
            ) STRICT;
            """,
            """
            CREATE TABLE IF NOT EXISTS prestamos (
                id INTEGER PRIMARY KEY,
                libro_id INTEGER NOT NULL,
                usuario_id INTEGER NOT NULL,
                fecha_prestamo TEXT NOT NULL,
                fecha_limite TEXT NOT NULL,
                fecha_devolucion TEXT,
                estado TEXT NOT NULL CHECK(estado IN ('Activo', 'Devuelto', 'Vencido')),
                FOREIGN KEY (libro_id) REFERENCES libros(id) ON DELETE CASCADE,
                FOREIGN KEY (usuario_id) REFERENCES usuarios(id) ON DELETE CASCADE
            ) STRICT;
            """,
            "CREATE INDEX IF NOT EXISTS idx_prestamos_libro ON prestamos(libro_id);",
            "CREATE INDEX IF NOT EXISTS idx_prestamos_usuario ON prestamos(usuario_id);",
            "PRAGMA foreign_keys = ON;",
            "PRAGMA user_version = 1;"
        };

        foreach (var sentencia in sentencias)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sentencia;
            command.ExecuteNonQuery();
        }
    }

    public void Reiniciar()
    {
        using var connection = GetConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            foreach (var tabla in new[] { "prestamos", "libros", "usuarios" })
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = $"DELETE FROM {tabla};";
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static string ObtenerRutaBaseDatos()
    {
        var carpetaBase = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(carpetaBase))
        {
            carpetaBase = AppContext.BaseDirectory;
        }

        var carpeta = Path.Combine(carpetaBase, "BibliotecaDeAlejandria");
        Directory.CreateDirectory(carpeta);

        return Path.Combine(carpeta, "biblioteca.db");
    }
}
