public class LibroService
{
    private readonly ILibroRepository _repositorio;

    public LibroService(ILibroRepository repositorio)
    {
        _repositorio = repositorio;
    }

    // Operaciones básicas
    public bool AgregarLibro(Libro libro)
    {
        if (_repositorio.ObtenerPorIsbn(libro.Isbn) != null)
            throw new DatosDuplicadosException("Ya existe un libro con ese ISBN.");
        _repositorio.Crear(libro);
        return true;
    }

    public bool ActualizarLibro(Libro libro) => _repositorio.Actualizar(libro);

    public bool EliminarLibro(string isbn)
    {
        var libro = _repositorio.ObtenerPorIsbn(isbn);
        return libro != null && _repositorio.Eliminar(libro.Id);
    }

    public List<Libro> ObtenerTodos() => _repositorio.ObtenerTodos().ToList();
    public List<Libro> ObtenerDisponibles() => _repositorio.ObtenerTodos().Where(l => l.Disponible).ToList();
    public List<Libro> ObtenerPrestados() => _repositorio.ObtenerTodos().Where(l => !l.Disponible).ToList();

    // Búsquedas
    public Libro? BuscarPorIsbn(string isbn) => _repositorio.ObtenerPorIsbn(isbn);
    public Libro? BuscarPorId(int id) => _repositorio.ObtenerPorId(id);

    public List<Libro> BuscarPorTitulo(string titulo) =>
        _repositorio.ObtenerTodos().Where(l => l.NombreLibro.Contains(titulo, StringComparison.OrdinalIgnoreCase)).ToList();

    public List<Libro> BuscarPorAutor(string autor) =>
        _repositorio.ObtenerTodos().Where(l => l.NombreAutor.Contains(autor, StringComparison.OrdinalIgnoreCase)).ToList();

    public List<Libro> BuscarPorCategoria(string categoria) =>
        _repositorio.ObtenerTodos().Where(l => l.Categoria.Contains(categoria, StringComparison.OrdinalIgnoreCase)).ToList();

    // Ordenación
    public List<Libro> OrdenarPorTitulo() => _repositorio.ObtenerTodos().OrderBy(l => l.NombreLibro).ToList();
    public List<Libro> OrdenarPorAnio() => _repositorio.ObtenerTodos().OrderBy(l => l.Anio).ToList();

    // KPIs
    public int TotalLibros() => _repositorio.Contar();
    public int LibrosDisponibles() => _repositorio.ContarDisponibles();
    public int LibrosPrestados() => _repositorio.ContarPrestados();
}
