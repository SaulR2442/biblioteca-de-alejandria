using System.Globalization;
using Microsoft.Data.Sqlite;

public class PrestamoRepository : IPrestamoRepository
{
    private const string FormatoFecha = "yyyy-MM-ddTHH:mm:ss";

    private readonly Database _database;

    public PrestamoRepository(Database database)
    {
        _database = database;
    }

    public long Crear(Prestamo prestamo)
    {
        using var connection = _database.GetConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO prestamos
                    (libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                VALUES
                    ($libroId, $usuarioId, $fechaPrestamo, $fechaLimite, $fechaDevolucion, $estado)
                RETURNING id;
                """;
            command.Parameters.AddWithValue("$libroId", prestamo.Libro.Id);
            command.Parameters.AddWithValue("$usuarioId", prestamo.Usuario.Id);
            command.Parameters.AddWithValue("$fechaPrestamo", prestamo.FechaPrestamo.ToString(FormatoFecha, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$fechaLimite", prestamo.FechaLimite.ToString(FormatoFecha, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$fechaDevolucion", (object?)prestamo.FechaDevolucion?.ToString(FormatoFecha, CultureInfo.InvariantCulture) ?? DBNull.Value);
            command.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());

            var id = (long)command.ExecuteScalar()!;

            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE libros
                SET disponible = 0
                WHERE id = $libroId
                  AND disponible = 1;
                """;
            update.Parameters.AddWithValue("$libroId", prestamo.Libro.Id);

            if (update.ExecuteNonQuery() == 0)
            {
                throw new LibroNoDisponibleException("El libro no está disponible para préstamo.");
            }

            transaction.Commit();
            prestamo.Id = (int)id;
            return id;
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19 || ex.SqliteExtendedErrorCode == 787)
        {
            transaction.Rollback();
            throw new OperacionNoPermitidaException("No se puede crear el préstamo: violación de integridad referencial.");
        }
        catch (SqliteException ex) when (ex.SqliteExtendedErrorCode == 275)
        {
            transaction.Rollback();
            throw new DatosInvalidosException("Los datos del préstamo no son válidos.");
        }
        catch (LibroNoDisponibleException)
        {
            throw;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public IReadOnlyList<Prestamo> ObtenerTodos()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            {SelectPrestamos}
            ORDER BY p.id;
            """;

        using var reader = command.ExecuteReader();
        var prestamos = new List<Prestamo>();

        while (reader.Read())
        {
            prestamos.Add(MapearPrestamo(reader));
        }

        return prestamos;
    }

    public Prestamo? ObtenerPorId(long id)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"""
            {SelectPrestamos}
            WHERE p.id = $id;
            """;
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapearPrestamo(reader) : null;
    }

    public bool Actualizar(Prestamo prestamo)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE prestamos
            SET libro_id = $libroId,
                usuario_id = $usuarioId,
                fecha_prestamo = $fechaPrestamo,
                fecha_limite = $fechaLimite,
                fecha_devolucion = $fechaDevolucion,
                estado = $estado
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$libroId", prestamo.Libro.Id);
        command.Parameters.AddWithValue("$usuarioId", prestamo.Usuario.Id);
        command.Parameters.AddWithValue("$fechaPrestamo", prestamo.FechaPrestamo.ToString(FormatoFecha, CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$fechaLimite", prestamo.FechaLimite.ToString(FormatoFecha, CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$fechaDevolucion", (object?)prestamo.FechaDevolucion?.ToString(FormatoFecha, CultureInfo.InvariantCulture) ?? DBNull.Value);
        command.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());
        command.Parameters.AddWithValue("$id", prestamo.Id);

        return command.ExecuteNonQuery() > 0;
    }

    public bool Eliminar(long id)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM prestamos WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);

        return command.ExecuteNonQuery() > 0;
    }

    public bool Devolver(long id, DateTime fechaDevolucion)
    {
        using var connection = _database.GetConnection();
        using var transaction = connection.BeginTransaction();

        try
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE prestamos
                SET estado = 'Devuelto',
                    fecha_devolucion = $fechaDevolucion
                WHERE id = $id
                  AND fecha_devolucion IS NULL
                RETURNING libro_id;
                """;
            command.Parameters.AddWithValue("$fechaDevolucion", fechaDevolucion.ToString(FormatoFecha, CultureInfo.InvariantCulture));
            command.Parameters.AddWithValue("$id", id);

            var libroIdObj = command.ExecuteScalar();

            if (libroIdObj is null)
            {
                transaction.Rollback();
                return false;
            }

            var libroId = (long)libroIdObj;

            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE libros SET disponible = 1 WHERE id = $libroId;";
            update.Parameters.AddWithValue("$libroId", libroId);

            if (update.ExecuteNonQuery() == 0)
            {
                throw new InvalidOperationException("El libro asociado al préstamo no existe.");
            }

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public int MarcarVencidos()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE prestamos
            SET estado = 'Vencido'
            WHERE estado = 'Activo'
              AND fecha_devolucion IS NULL
              AND fecha_limite < $ahora;
            """;
        command.Parameters.AddWithValue("$ahora", DateTime.Now.ToString(FormatoFecha, CultureInfo.InvariantCulture));

        return command.ExecuteNonQuery();
    }

    public int Contar()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM prestamos;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ContarPorEstado(EstadoPrestamo estado)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM prestamos WHERE estado = $estado;";
        command.Parameters.AddWithValue("$estado", estado.ToString());

        return Convert.ToInt32(command.ExecuteScalar());
    }

    public int ContarAbiertosPorUsuario(long usuarioId)
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM prestamos
            WHERE usuario_id = $usuarioId
              AND fecha_devolucion IS NULL;
            """;
        command.Parameters.AddWithValue("$usuarioId", usuarioId);

        return Convert.ToInt32(command.ExecuteScalar());
    }

    public double PromedioDiasPrestamo()
    {
        using var connection = _database.GetConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT AVG(julianday(fecha_devolucion) - julianday(fecha_prestamo))
            FROM prestamos
            WHERE fecha_devolucion IS NOT NULL;
            """;

        var resultado = command.ExecuteScalar();
        return resultado is null or DBNull ? 0 : Convert.ToDouble(resultado);
    }

    private const string SelectPrestamos = """
        SELECT p.id, p.fecha_prestamo, p.fecha_limite, p.fecha_devolucion, p.estado,
               l.id, l.isbn, l.titulo, l.autor, l.categoria, l.anio, l.disponible,
               u.id, u.documento, u.nombre, u.apellido, u.edad, u.telefono, u.activo
        FROM prestamos p
        INNER JOIN libros l ON l.id = p.libro_id
        INNER JOIN usuarios u ON u.id = p.usuario_id
        """;

    private static Prestamo MapearPrestamo(SqliteDataReader reader)
    {
        var libro = new Libro
        {
            Id = (int)reader.GetInt64(5),
            Isbn = reader.GetString(6),
            NombreLibro = reader.GetString(7),
            NombreAutor = reader.GetString(8),
            Categoria = reader.GetString(9),
            Anio = (int)reader.GetInt64(10),
            Disponible = reader.GetInt64(11) == 1
        };

        var usuario = new Usuario
        {
            Id = (int)reader.GetInt64(12),
            Documento = reader.GetString(13),
            Nombre = reader.GetString(14),
            Apellido = reader.GetString(15),
            Edad = (int)reader.GetInt64(16),
            Telefono = reader.GetString(17),
            Activo = reader.GetInt64(18) == 1
        };

        var prestamo = new Prestamo
        {
            Id = (int)reader.GetInt64(0),
            Libro = libro,
            Usuario = usuario,
            FechaPrestamo = DateTime.ParseExact(reader.GetString(1), FormatoFecha, CultureInfo.InvariantCulture),
            FechaLimite = DateTime.ParseExact(reader.GetString(2), FormatoFecha, CultureInfo.InvariantCulture),
            FechaDevolucion = reader.IsDBNull(3)
                ? null
                : DateTime.ParseExact(reader.GetString(3), FormatoFecha, CultureInfo.InvariantCulture),
            Estado = Enum.Parse<EstadoPrestamo>(reader.GetString(4))
        };

        prestamo.ActualizarEstado();
        return prestamo;
    }
}
