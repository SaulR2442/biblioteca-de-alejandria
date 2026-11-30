public interface IUsuarioRepository
{
    long Crear(Usuario usuario);
    IReadOnlyList<Usuario> ObtenerTodos();
    Usuario? ObtenerPorId(long id);
    Usuario? ObtenerPorDocumento(string documento);
    bool Actualizar(Usuario usuario);
    bool Eliminar(long id);
    int Contar();
    int ContarActivos();
    int ContarInactivos();
}
