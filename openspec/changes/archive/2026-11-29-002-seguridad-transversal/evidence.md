# Evidencia de Pruebas — Change `002-seguridad-transversal`

Fecha de verificación: `2026-11-29`  
Proyecto de pruebas: `tests/GHL.Application.Tests/GHL.Application.Tests.csproj` (xUnit, .NET 11)

## 1. Suite automatizada (`dotnet test GHL.sln`)

Total: **21 pruebas superadas, 0 fallidas, 0 omitidas**.

### 1.1 Aislamiento de datos y reglas de jornada (`WorkSessionServiceTests`) — 7 pruebas
- `GetByIdAsync_ReturnsNull_WhenSessionBelongsToAnotherUser`: verifica que `IWorkSessionRepository.GetByIdAsync(userId, id)` devuelve la jornada al propietario y `null` a otro usuario.
- `StartBreakAsync_ThrowsInvalidOperationException_WhenOnlyAnotherUserHasActiveSession`: verifica que un usuario no puede iniciar pausa sobre la jornada activa de otro usuario.
- `ClockOutAsync_ThrowsInvalidOperationException_WhenOnlyAnotherUserHasActiveSession`: verifica que un usuario no puede cerrar la jornada activa de otro usuario.
- `GetHistoryAsync_ReturnsOnlySessionsOfAuthenticatedUser`: verifica que el historial devuelve únicamente registros del usuario autenticado.
- `ClockInAsync_ThrowsInvalidOperationException_WhenUserAlreadyHasActiveSession`: verifica la regla de negocio de doble entrada.
- `StartBreakAsync_ThrowsInvalidOperationException_WhenUserAlreadyHasActiveBreak`: verifica la regla de negocio de doble pausa.
- `ClockOutAsync_ThrowsInvalidOperationException_WhenBreakIsStillOpen`: verifica la regla de negocio de salida con pausa abierta.

### 1.2 API autenticada con JWT Bearer (`SessionsApiAuthIntegrationTests`, `WebApplicationFactory<Program>`) — 2 pruebas
- `ClockIn_WithoutToken_Returns401Unauthorized`: verifica que `POST /api/sessions/clock-in` sin credenciales responde `401 Unauthorized`.
- `ClockIn_WithValidJwtToken_CreatesSessionForTokenUser`: genera un token JWT firmado con `Jwt:SigningKey`, `Jwt:Issuer` y `Jwt:Audience` y verifica que `POST /api/sessions/clock-in` responde `200 OK` creando la jornada a nombre del claim `NameIdentifier` del token.

### 1.3 Páginas protegidas y manejo de errores en Blazor (`BlazorAuthAndErrorIntegrationTests`, `WebApplicationFactory<BlazorApp::Program>`) — 12 pruebas
- `ProtectedPages_WhenAnonymous_RedirectToLogin` (`/`, `/history`, `/statistics`, `/settings`): verifica redirección `302` hacia `/Account/Login` para usuarios anónimos.
- `PublicAccountAndErrorPages_WhenAnonymous_Return200Ok` (`/Account/Login`, `/Account/Register`, `/Account/ForgotPassword`, `/Account/ResetPassword`, `/Account/ConfirmEmail`, `/Account/ConfirmEmailChange`, `/Error`): verifica respuesta `200 OK` sin exigir sesión.
- `Login_WhenDatabaseUnavailable_ShowsGenericMessageWithoutInternalDetails`: simula un fallo de conexión con nombres internos de servidor/BD y verifica que la respuesta muestra `"El servicio no está disponible temporalmente"` sin filtrar detalles internos.

## 2. Verificación en vivo con SQL Server detenido (Tarea 4.5)

Con el servicio de SQL Server detenido en el equipo local, se levantó `GHL.BlazorApp` en `http://127.0.0.1:5099` y se ejecutó un flujo real `GET /Account/Login` + `POST /Account/PerformLogin` (con token antiforgery):

- **Redirección y respuesta HTTP**: `200 OK` en `http://127.0.0.1:5099/Account/Login?error=ServiceUnavailable&returnUrl=/`.
- **Mensaje en interfaz**: `HAS_SERVICE_UNAVAILABLE=True` (`"El servicio no está disponible temporalmente. Inténtalo de nuevo más tarde."`).
- **Ausencia de detalles internos en UI**: `HAS_SQL_SERVER=False` (sin `SqlException`, nombres de servidor ni nombres de base de datos en el HTML).
- **Registro en servidor (`ILogger`)**: se registró el detalle técnico completo de la excepción de SQL Server (`Error Number:2,State:0,Class:20` en `AccountController.Login`).

## 3. Validación OpenSpec
- `openspec validate --all`: **9/9 elementos válidos** (`0` fallos).
