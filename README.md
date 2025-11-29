# Ventanilla Única V3 (Enterprise Edition)

Sistema de gestión documental gubernamental diseñado con arquitectura empresarial en .NET 8.

## 🏗 Arquitectura

El sistema sigue estrictamente **Onion Architecture** y principios **DDD**:

*   **VentanillaUnica.Domain**: Entidades, Excepciones y Reglas de Negocio puras.
*   **VentanillaUnica.Application**: Interfaces, DTOs, Validaciones (FluentValidation) y Mappers.
*   **VentanillaUnica.Infrastructure**: Implementación de persistencia (EF Core), Servicios externos (Hangfire, QuestPDF, iText7, SMTP) e Identidad.
*   **VentanillaUnica.Web**: Capa de presentación ASP.NET Core MVC.

## 🚀 Características Clave

1.  **Seguridad e Identidad**:
    *   ASP.NET Core Identity con `ApplicationUser` vinculado a `Dependencia`.
    *   Claims personalizados (`DependenciaId`) para filtrado de datos.
    *   Auditoría Forense (`AuditInterceptor`) que registra cambios y snapshots JSON.
    *   Sanitización HTML (OWASP) para contenido enriquecido.

2.  **Gestión Documental**:
    *   **Radicación Entrante**: Numeración atómica garantizada (Transacciones Serializables).
    *   **Stickers**: Generación de PDF (10x3cm) con código de barras 128 (QuestPDF + ZXing).
    *   **Radicación Saliente**: Máquina de estados (`Borrador` -> `Revisión` -> `Aprobado` -> `Firmado`).
    *   **Firma Digital**: Integración con iText7 para firma PAdES.

3.  **UX/UI**:
    *   Buscador de Remitentes con Select2 (AJAX).
    *   Semáforos de vencimiento en bandeja de entrada.
    *   Editor WYSIWYG (TinyMCE) para redacción de documentos.

## 🛠 Stack Tecnológico

*   **.NET 8 SDK**
*   **SQL Server** (Entity Framework Core 8)
*   **Hangfire** (Background Jobs)
*   **Serilog** (Logging estructurado)
*   **QuestPDF** & **ZXing.Net** (Reportes y Códigos de Barra)
*   **Bootstrap 5** & **jQuery**

## 🔧 Configuración y Despliegue

1.  **Base de Datos**:
    Configurar la cadena de conexión en `appsettings.json`:
    ```json
    "ConnectionStrings": {
      "DefaultConnection": "Server=.;Database=VentanillaV3;Trusted_Connection=True;TrustServerCertificate=True"
    }
    ```

2.  **Ejecutar Migraciones** (Si aplica, o dejar que `EnsureCreated` actúe):
    ```bash
    dotnet ef database update
    ```

3.  **Usuarios por Defecto (Seeding)**:
    *   **Admin**: `admin` / `Admin123!` (Rol: Administrador, Dep: Secretaría General)

## 📦 Estructura de Carpetas (Storage)

El sistema creará automáticamente la estructura en `C:\Uploads\VentanillaUnica` (configurable):
*   `{Año}/{Mes}/ENTRADA_xxxx.pdf`
*   `{Año}/{Mes}/SALIDA_xxxx.pdf`
