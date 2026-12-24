# Tasks: Seguridad transversal

## 1. API protegida (GHL.WebApi)
- [x] 1.1 Configurar la autenticación JWT Bearer con clave o autoridad leída de configuración fuera del repositorio
- [x] 1.2 Agregar `UseAuthentication()` antes de `UseAuthorization()` y una política por defecto que exige usuario autenticado
- [x] 1.3 Quitar `{userId}` de las rutas de `SessionsController` y obtener el usuario del claim `NameIdentifier`
- [x] 1.4 Definir en Swagger el esquema Bearer para poder probar con token
- [x] 1.5 Mover los orígenes de CORS a configuración
- [x] 1.6 Verificar los 2 scenarios de "API Autenticada"
- [x] 1.7 Agregar una prueba de integración con WebApplicationFactory que genere un token JWT con la clave configurada (Jwt:SigningKey, Issuer, Audience) y verifique: sin token responde 401; con token válido el clock-in crea la jornada a nombre del usuario del token

## 2. Autorización por defecto (GHL.BlazorApp)
- [x] 2.1 Definir la política por defecto que exige usuario autenticado en `Program.cs`
- [x] 2.2 Marcar con `[AllowAnonymous]` las páginas de cuenta y Error, y las acciones públicas de `AccountController`
- [x] 2.3 Verificar que Login, Register y las páginas de recuperación siguen abiertas para un usuario anónimo
- [x] 2.4 Verificar los 2 scenarios de "Páginas Protegidas por Defecto"

## 3. Aislamiento de datos
- [x] 3.1 Cambiar `GetByIdAsync` a `GetByIdAsync(userId, id)` filtrando por propietario en repositorio e interfaz
- [x] 3.2 Revisar que todos los métodos del servicio y del repositorio filtren por el `userId` recibido
- [x] 3.3 Verificar los 2 scenarios de "Aislamiento de Datos por Usuario"

## 4. Mensajes de error
- [x] 4.1 Reemplazar `ex.Message` por un mensaje genérico en Register, Settings y Home, registrando la excepción con `ILogger`
- [x] 4.2 Reemplazar los `Console.WriteLine` de error en History y Statistics por `ILogger` y mostrar un mensaje al usuario
- [x] 4.3 Mantener visibles los mensajes de las reglas de negocio de jornadas y pausas
- [x] 4.4 Capturar en `AccountController` los fallos de acceso a datos durante el login (por ejemplo `SqlException`), registrarlos con `ILogger` y mostrar un mensaje genérico de servicio no disponible, sin nombres de servidor ni de base de datos
- [x] 4.5 Verificar los 3 scenarios de "Mensajes de Error sin Detalles Internos", incluido el de base de datos no disponible (por ejemplo, con el servicio de SQL Server detenido)

## 5. Pruebas
- [x] 5.1 Crear el proyecto `tests/GHL.Application.Tests` (xUnit) y agregarlo a `GHL.sln`
- [x] 5.2 Escribir pruebas de aislamiento: un usuario no puede obtener, iniciar pausa ni cerrar la jornada de otro
- [x] 5.3 Escribir pruebas de las reglas de jornada: doble entrada, doble pausa y salida con pausa abierta
