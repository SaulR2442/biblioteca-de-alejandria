using Microsoft.Data.Sqlite;

public class LibroRepository : ILibroRepository
{
    private readonly Database _database;

    public LibroRepository(Database database)
    {
        _database = database;
    }

    public long Crear(Libro libro)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO libros (isbn, titulo, autor, categoria, anio, disponible)
            VALUES ($isbn, $titulo, $autor, $categoria, $anio, $disponible)
            RETURNING id;
            """;
        command.Parameters.AddWithValue("$isbn", libro.Isbn);
        command.Parameters.AddWithValue("$titulo", libro.NombreLibro);
        command.Parameters.AddWithValue("$autor", libro.NombreAutor);
        command.Parameters.AddWithValue("$categoria", libro.Categoria);
        command.Parameters.AddWithValue("$anio", libro.Anio);
        command.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);

        try
        {
            var id = (long)command.ExecuteScalar()!;
            libro.Id = (int)id;
            return id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 || ex.SqliteExtendedErrorCode == 2067)
        {
            throw new DatosDuplicadosException("Ya existe un libro con ese ISBN.");
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 275)
        {
            throw new DatosInvalidosException("Los datos del libro no son válidos.");
        }
    }

    public IReadOnlyList<Libro> ObtenerTodos()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, isbn, titulo, autor, categoria, anio, disponible
            FROM libros
            ORDER BY id;
            """;

        using var reader = command.ExecuteReader();
        var libros = new List<Libro>();

        while (reader.Read())
        {
            libros.Add(MapearLibro(reader));
        }

        return libros;
    }

    public Libro? ObtenerPorId(long id)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, isbn, titulo, autor, categoria, anio, disponible
            FROM libros
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearLibro(reader) : null;
    }

    public Libro? ObtenerPorIsbn(string isbn)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, isbn, titulo, autor, categoria, anio, disponible
            FROM libros
            WHERE isbn = $isbn;
            """;
        command.Parameters.AddWithValue("$isbn", isbn);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearLibro(reader) : null;
    }

    public bool Actualizar(Libro libro)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE libros
            SET isbn = $isbn,
                titulo = $titulo,
                autor = $autor,
                categoria = $categoria,
                anio = $anio,
                disponible = $disponible
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$isbn", libro.Isbn);
        command.Parameters.AddWithValue("$titulo", libro.NombreLibro);
        command.Parameters.AddWithValue("$autor", libro.NombreAutor);
        command.Parameters.AddWithValue("$categoria", libro.Categoria);
        command.Parameters.AddWithValue("$anio", libro.Anio);
        command.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);
        command.Parameters.AddWithValue("$id", libro.Id);

        return command.ExecuteNonQuery() > 0;
    }

    public bool Eliminar(long id)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM libros WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);

        return command.ExecuteNonQuery() > 0;
    }

    public int Contar()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM libros;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ContarDisponibles()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM libros WHERE disponible = 1;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ContarPrestados()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM libros WHERE disponible = 0;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static Libro MapearLibro(SqliteDataReader reader) => new()
    {
        Id = (int)reader.GetInt64(0),
        Isbn = reader.GetString(1),
        NombreLibro = reader.GetString(2),
        NombreAutor = reader.GetString(3),
        Categoria = reader.GetString(4),
        Anio = (int)reader.GetInt64(5),
        Disponible = reader.GetInt64(6) == 1
    };
}
