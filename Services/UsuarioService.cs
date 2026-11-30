public class UsuarioService
{
    private readonly IUsuarioRepository _repositorio;

    public UsuarioService(IUsuarioRepository repositorio)
    {
        _repositorio = repositorio;
    }

    // Operaciones básicas
    public bool AgregarUsuario(Usuario usuario)
    {
        if (_repositorio.ObtenerPorDocumento(usuario.Documento) != null)
            throw new DatosDuplicadosException("Ya existe un usuario con ese documento.");
        _repositorio.Crear(usuario);
        return true;
    }

    public bool ActualizarUsuario(Usuario usuario) => _repositorio.Actualizar(usuario);

    public bool EliminarUsuario(string documento)
    {
        var usuario = _repositorio.ObtenerPorDocumento(documento);
        return usuario != null && _repositorio.Eliminar(usuario.Id);
    }

    // Eliminación lógica
    public bool CambiarEstado(string documento, bool activo)
    {
        var usuario = _repositorio.ObtenerPorDocumento(documento);
        if (usuario == null) return false;
        usuario.Activo = activo;
        return _repositorio.Actualizar(usuario);
    }

    public List<Usuario> ObtenerTodos() => _repositorio.ObtenerTodos().ToList();

    // Búsquedas
    public Usuario? BuscarPorDocumento(string documento) => _repositorio.ObtenerPorDocumento(documento);

    public Usuario? BuscarPorId(int id) => _repositorio.ObtenerPorId(id);

    public List<Usuario> BuscarPorNombre(string nombre) =>
        _repositorio.ObtenerTodos().Where(u => u.NombreCompleto.Contains(nombre, StringComparison.OrdinalIgnoreCase)).ToList();

    // Ordenación
    public List<Usuario> OrdenarPorNombre() => _repositorio.ObtenerTodos().OrderBy(u => u.NombreCompleto).ToList();

    // KPIs
    public int TotalUsuarios() => _repositorio.Contar();
    public int UsuariosActivos() => _repositorio.ContarActivos();
    public int UsuariosInactivos() => _repositorio.ContarInactivos();
}
