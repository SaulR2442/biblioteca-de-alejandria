using Microsoft.Data.Sqlite;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly Database _database;

    public UsuarioRepository(Database database)
    {
        _database = database;
    }

    public long Crear(Usuario usuario)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO usuarios (documento, nombre, apellido, edad, telefono, activo)
            VALUES ($documento, $nombre, $apellido, $edad, $telefono, $activo)
            RETURNING id;
            """;
        command.Parameters.AddWithValue("$documento", usuario.Documento);
        command.Parameters.AddWithValue("$nombre", usuario.Nombre);
        command.Parameters.AddWithValue("$apellido", usuario.Apellido);
        command.Parameters.AddWithValue("$edad", usuario.Edad);
        command.Parameters.AddWithValue("$telefono", usuario.Telefono);
        command.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);

        try
        {
            var id = (long)command.ExecuteScalar()!;
            usuario.Id = (int)id;
            return id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 || ex.SqliteExtendedErrorCode == 2067)
        {
            throw new DatosDuplicadosException("Ya existe un usuario con ese documento.");
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 275)
        {
            throw new DatosInvalidosException("Los datos del usuario no son válidos.");
        }
    }

    public IReadOnlyList<Usuario> ObtenerTodos()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, documento, nombre, apellido, edad, telefono, activo
            FROM usuarios
            ORDER BY id;
            """;

        using var reader = command.ExecuteReader();
        var usuarios = new List<Usuario>();

        while (reader.Read())
        {
            usuarios.Add(MapearUsuario(reader));
        }

        return usuarios;
    }

    public Usuario? ObtenerPorId(long id)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, documento, nombre, apellido, edad, telefono, activo
            FROM usuarios
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearUsuario(reader) : null;
    }

    public Usuario? ObtenerPorDocumento(string documento)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, documento, nombre, apellido, edad, telefono, activo
            FROM usuarios
            WHERE documento = $documento;
            """;
        command.Parameters.AddWithValue("$documento", documento);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearUsuario(reader) : null;
    }

    public bool Actualizar(Usuario usuario)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE usuarios
            SET documento = $documento,
                nombre = $nombre,
                apellido = $apellido,
                edad = $edad,
                telefono = $telefono,
                activo = $activo
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$documento", usuario.Documento);
        command.Parameters.AddWithValue("$nombre", usuario.Nombre);
        command.Parameters.AddWithValue("$apellido", usuario.Apellido);
        command.Parameters.AddWithValue("$edad", usuario.Edad);
        command.Parameters.AddWithValue("$telefono", usuario.Telefono);
        command.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
        command.Parameters.AddWithValue("$id", usuario.Id);

        return command.ExecuteNonQuery() > 0;
    }

    public bool Eliminar(long id)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM usuarios WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);

        return command.ExecuteNonQuery() > 0;
    }

    public int Contar()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM usuarios;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ContarActivos()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM usuarios WHERE activo = 1;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ContarInactivos()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM usuarios WHERE activo = 0;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static Usuario MapearUsuario(SqliteDataReader reader) => new()
    {
        Id = (int)reader.GetInt64(0),
        Documento = reader.GetString(1),
        Nombre = reader.GetString(2),
        Apellido = reader.GetString(3),
        Edad = (int)reader.GetInt64(4),
        Telefono = reader.GetString(5),
        Activo = reader.GetInt64(6) == 1
    };
}
