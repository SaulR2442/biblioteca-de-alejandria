# Biblioteca de Alejandría

Aplicación de consola en **C# (.NET 10)** para gestionar una biblioteca. El proyecto evolucionó desde un menú simulado (EV06) a un modelo con POO (EV07), una capa de servicios con colecciones dinámicas `List<T>` (EV08) y persistencia con SQLite y patrón repositorio (EV10).

## Estructura del proyecto

```text
/Data
  Database.cs
/Exceptions
  BibliotecaExceptions.cs
/Models
  Libro.cs
  Usuario.cs
  Prestamo.cs
  EstadoPrestamo.cs
/Repositories
  ILibroRepository.cs
  LibroRepository.cs
  IUsuarioRepository.cs
  UsuarioRepository.cs
  IPrestamoRepository.cs
  PrestamoRepository.cs
/Services
  LibroService.cs
  UsuarioService.cs
  PrestamoService.cs
Program.cs
```

## Funcionalidades

- **Menú principal**: navegación entre módulos, validación básica de entrada y salida con confirmación.
- **Libros**: registrar, listar (todos/disponibles/prestados), detalle por ISBN, actualizar, eliminar. No permite eliminar un libro prestado.
- **Usuarios**: registrar, listar/ordenar por nombre, detalle por documento, actualizar, activar/desactivar, eliminar. No permite eliminar usuarios con préstamos activos.
- **Préstamos**: crear con validaciones (usuario activo, libro disponible, límite de préstamos), listar/ordenar por fecha límite, detalle por ID, registrar devolución, eliminar préstamos cerrados.
- **Búsquedas y reportes**: búsqueda de libros por título/autor/ISBN/categoría; usuarios por nombre/documento; reportes por usuario/libro, vencidos y resumen general.
- **KPIs**: total de libros/disponibles/prestados, usuarios activos/inactivos, préstamos activos/vencidos/devueltos y promedio de días de préstamo.
- **Comparación Array vs List**: demo en consola desde el menú Reportes/KPIs.
- **Datos de prueba**: `SeedData()` carga datos iniciales al iniciar solo si la base de datos está vacía.
- **Persistencia real**: los datos se guardan en SQLite y sobreviven al reinicio de la aplicación.

## Modelos (POO)

- `Libro`: ISBN, autor, título, categoría, año, disponibilidad; `ResumenCorto()`, `DetalleCompleto()`, `Linea()`.
- `Usuario`: documento, nombre, apellido, edad, teléfono, activo; `ResumenCorto()`, `DetalleCompleto()`, `Linea()`.
- `Prestamo`: libro, usuario, fechas, estado; `EstaVencido()`, `DiasTranscurridos()`, `ActualizarEstado()`.
- `EstadoPrestamo`: `Activo`, `Devuelto`, `Vencido`.

## Servicios (con Repositorios)

Cada servicio recibe sus repositorios por inyección de dependencias:

- `LibroService(ILibroRepository)`: agregar, eliminar, obtener, buscar por ISBN/título/autor/categoría, ordenar por título/año, KPIs.
- `UsuarioService(IUsuarioRepository)`: agregar, eliminar, cambiar estado, buscar por documento/nombre, ordenar por nombre, KPIs.
- `PrestamoService(IPrestamoRepository, ILibroRepository, IUsuarioRepository)`: validar/registrar/devolver/eliminar, buscar por ID/estado/usuario/libro, ordenar por fecha límite, KPIs.

## Capa de Datos y Repositorios (EV10)

- `Data/Database.cs`: configuración de la conexión SQLite, inicialización del esquema, ruta de la base de datos en `LocalApplicationData`.
- `Repositories/`: interfaces e implementaciones con consultas parametrizadas, `using` para liberación de recursos, mapeo manual a modelos.
- **Esquema SQLite** (`STRICT`, PK, FK, CHECK, NOT NULL, UNIQUE):
  - `libros(id, isbn, titulo, autor, categoria, anio, disponible)`
  - `usuarios(id, documento, nombre, apellido, edad, telefono, activo)`
  - `prestamos(id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)`
- **Transacciones** en `PrestamoRepository.Crear` (inserta préstamo + marca libro no disponible) y `Devolver` (marca préstamo devuelto + marca libro disponible).
- **Excepciones personalizadas**: `DatosDuplicadosException`, `DatosInvalidosException`, `LibroNoDisponibleException`, `OperacionNoPermitidaException`, etc.
- **KPIs con `ExecuteScalar`**: conteos y promedio de días de préstamo resueltos en SQL.

## Ejecución

```bash
dotnet build
dotnet run
```

## Ubicación de la base de datos

La base de datos se crea automáticamente en:

- **Linux**: `~/.local/share/BibliotecaDeAlejandria/biblioteca.db`
- **Windows**: `%LOCALAPPDATA%\BibliotecaDeAlejandria\biblioteca.db`
- **macOS**: `~/Library/Application Support/BibliotecaDeAlejandria/biblioteca.db`

Para inspeccionarla:

```bash
sqlite3 "$HOME/.local/share/BibliotecaDeAlejandria/biblioteca.db" ".tables"
sqlite3 "$HOME/.local/share/BibliotecaDeAlejandria/biblioteca.db" ".schema"
sqlite3 "$HOME/.local/share/BibliotecaDeAlejandria/biblioteca.db" "SELECT * FROM libros;"
```

## Checklist de pruebas EV10

- [ ] `dotnet build` sin errores
- [ ] Registro de libro → persiste en BD
- [ ] Registro de usuario → persiste en BD
- [ ] Préstamo válido → libro queda no disponible
- [ ] Préstamo con ISBN duplicado → mensaje controlado
- [ ] Préstamo con documento duplicado → mensaje controlado
- [ ] Préstamo libro no disponible → `LibroNoDisponibleException`
- [ ] Préstamo usuario inactivo → `UsuarioInactivoException`
- [ ] Préstamo límite 3 abiertos → `OperacionNoPermitidaException`
- [ ] Devolución → libro queda disponible
- [ ] Rollback de transacción ante error
- [ ] Eliminar libro prestado → bloqueado
- [ ] Eliminar usuario con préstamos abiertos → bloqueado
- [ ] Eliminar libro/usuario solo con historial → `CASCADE` borra préstamos
- [ ] KPIs y promedio de días correctos
- [ ] Cerrar y volver a abrir la app → datos conservados
- [ ] `ResetData` vacía todas las tablas en transacción

## Git Flow

El desarrollo se gestiona con ramas `feature/*`, integración en `develop` y cierre en `main`. Los commits usan mensajes claros (`feat:`, `fix:`, `docs:`, `merge:`).

### Ramas EV10

```
feature/sqlite-setup
feature/database-schema
feature/libro-repository
feature/usuario-repository
feature/prestamo-repository
feature/prestamo-transactions
feature/services-refactor
feature/data-exceptions
feature/readme-ev10
release/1.1.0
```

### Cierre de release (local)

```bash
git checkout -b release/1.1.0 develop
# ajustar versión y docs
git commit -m "chore: prepare release 1.1.0"

git checkout main
git merge --no-ff release/1.1.0 -m "merge: release/1.1.0 into main"
git tag -a v1.1.0 -m "Biblioteca de Alejandría v1.1.0 - SQLite persistence"

git checkout develop
git merge --no-ff release/1.1.0 -m "merge: release/1.1.0 into develop"
```

## Requisitos

- .NET 10 SDK
- `Microsoft.Data.Sqlite 10.0.*`