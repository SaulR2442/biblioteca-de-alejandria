public abstract class BibliotecaException : Exception
{
    protected BibliotecaException(string mensaje) : base(mensaje) { }
}

public class DatosDuplicadosException : BibliotecaException
{
    public DatosDuplicadosException(string mensaje) : base(mensaje) { }
}

public class DatosInvalidosException : BibliotecaException
{
    public DatosInvalidosException(string mensaje) : base(mensaje) { }
}

public class LibroNoDisponibleException : BibliotecaException
{
    public LibroNoDisponibleException(string mensaje) : base(mensaje) { }
}

public class UsuarioInactivoException : BibliotecaException
{
    public UsuarioInactivoException(string mensaje) : base(mensaje) { }
}

public class LimitePrestamosException : BibliotecaException
{
    public LimitePrestamosException(string mensaje) : base(mensaje) { }
}

public class OperacionNoPermitidaException : BibliotecaException
{
    public OperacionNoPermitidaException(string mensaje) : base(mensaje) { }
}