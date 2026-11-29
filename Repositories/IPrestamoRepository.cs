public interface IPrestamoRepository
{
    long Crear(Prestamo prestamo);
    IReadOnlyList<Prestamo> ObtenerTodos();
    Prestamo? ObtenerPorId(long id);
    bool Actualizar(Prestamo prestamo);
    bool Eliminar(long id);
    bool Devolver(long id, DateTime fechaDevolucion);
    int MarcarVencidos();
    int Contar();
    int ContarPorEstado(EstadoPrestamo estado);
    int ContarAbiertosPorUsuario(long usuarioId);
    double PromedioDiasPrestamo();
}
