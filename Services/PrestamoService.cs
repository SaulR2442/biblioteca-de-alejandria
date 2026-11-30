public class PrestamoService
{
    private const int MaxPrestamosAbiertos = 3;
    private readonly IPrestamoRepository _repositorio;

    public PrestamoService(IPrestamoRepository repositorio)
    {
        _repositorio = repositorio;
    }

    // Devuelve el motivo del rechazo, o null si el préstamo es válido
    public string? ValidarPrestamo(Libro? libro, Usuario? usuario)
    {
        if (usuario == null) return "El usuario no existe.";
        if (!usuario.Activo) return "El usuario está inactivo.";
        if (libro == null) return "El libro no existe.";
        if (!libro.Disponible) return "El libro no está disponible.";
        if (_repositorio.ContarAbiertosPorUsuario(usuario.Id) >= MaxPrestamosAbiertos)
            return $"El usuario ya tiene {MaxPrestamosAbiertos} préstamos abiertos.";
        return null;
    }

    public Prestamo RegistrarPrestamo(Libro libro, Usuario usuario, int dias = 7, DateTime? fechaPrestamo = null)
    {
        var error = ValidarPrestamo(libro, usuario);
        if (error != null) throw new OperacionNoPermitidaException(error);

        var prestamo = new Prestamo(0, libro, usuario, fechaPrestamo ?? DateTime.Now, dias);
        _repositorio.Crear(prestamo);
        libro.Disponible = false;
        prestamo.ActualizarEstado();
        return prestamo;
    }

    public bool DevolverPrestamo(int id, DateTime? fechaDevolucion = null)
    {
        var prestamo = BuscarPorId(id);
        if (prestamo == null || prestamo.Estado == EstadoPrestamo.Devuelto) return false;

        var devuelto = _repositorio.Devolver(id, fechaDevolucion ?? DateTime.Now);
        if (devuelto) prestamo.Libro.Disponible = true;
        return devuelto;
    }

    // Solo se puede eliminar un préstamo cerrado
    public bool EliminarPrestamo(int id)
    {
        var prestamo = BuscarPorId(id);
        if (prestamo == null || prestamo.Estado != EstadoPrestamo.Devuelto) return false;
        return _repositorio.Eliminar(id);
    }

    public List<Prestamo> ObtenerTodos()
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ObtenerTodos().ToList();
    }

    // Abiertos = activos + vencidos (todo lo que no se ha devuelto)
    public List<Prestamo> ObtenerAbiertos() =>
        ObtenerTodos().Where(p => p.Estado != EstadoPrestamo.Devuelto).ToList();

    public List<Prestamo> ObtenerCerrados() => BuscarPorEstado(EstadoPrestamo.Devuelto);

    // Búsquedas
    public Prestamo? BuscarPorId(int id)
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ObtenerPorId(id);
    }

    public List<Prestamo> BuscarPorEstado(EstadoPrestamo estado)
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ObtenerTodos().Where(p => p.Estado == estado).ToList();
    }

    public List<Prestamo> ObtenerPorUsuario(string documento)
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ObtenerTodos().Where(p => p.Usuario.Documento == documento).ToList();
    }

    public List<Prestamo> ObtenerPorLibro(string isbn)
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ObtenerTodos().Where(p => p.Libro.Isbn == isbn).ToList();
    }

    public bool TienePrestamosAbiertos(Usuario usuario) =>
        ObtenerPorUsuario(usuario.Documento).Any(p => p.Estado != EstadoPrestamo.Devuelto);

    // Ordenación
    public List<Prestamo> OrdenarPorFechaLimite()
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ObtenerTodos().OrderBy(p => p.FechaLimite).ToList();
    }

    // KPIs
    public int TotalPrestamos() => _repositorio.Contar();

    public int PrestamosActivos()
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ContarPorEstado(EstadoPrestamo.Activo);
    }

    public int PrestamosVencidos()
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ContarPorEstado(EstadoPrestamo.Vencido);
    }

    public int PrestamosDevueltos()
    {
        _repositorio.MarcarVencidos();
        return _repositorio.ContarPorEstado(EstadoPrestamo.Devuelto);
    }

    public double PromedioDiasPrestamo() => _repositorio.PromedioDiasPrestamo();
}
