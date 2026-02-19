# Sistema de Facturación (.NET 10)

Este es un sistema de facturación básico desarrollado con ASP.NET Core MVC, diseñado con un enfoque funcional y sencillo utilizando Bootstrap estándar.

## Requisitos Previos

*   **SDK de .NET 10**: Asegúrese de tener instalada la versión 10 del SDK de .NET.
*   **SQL Server LocalDB**: El proyecto utiliza LocalDB por defecto.

## Pasos para Levantar el Proyecto

Siga estos pasos en orden para configurar el entorno y ejecutar la aplicación:

### 1. Clonar o Descargar el Proyecto
Abra una terminal en la carpeta raíz del proyecto.

### 2. Restaurar Dependencias
Ejecute el siguiente comando para descargar los paquetes NuGet necesarios:
```bash
dotnet restore
```

### 3. Configurar la Base de Datos (Migraciones)
El proyecto ya incluye las migraciones necesarias. Para crear la base de datos y las tablas, ejecute:
```bash
dotnet ef database update
```
*Nota: Si no tiene instalada la herramienta `dotnet-ef`, instálela globalmente con: `dotnet tool install --global dotnet-ef`.*

### 4. Ejecutar la Aplicación
Inicie el servidor de desarrollo:
```bash
dotnet run
```
La aplicación estará disponible por defecto en `https://localhost:5001` o `http://localhost:5000` (revise la salida de la terminal).

### 5. Inicializar Datos de Prueba (Nicaragua)
Al entrar por primera vez, el sistema estará vacío. Para cargar el catálogo de productos nicaragüenses (Café, Ron Flor de Caña, Frijoles, etc.), clientes y sucursales:

1.  Navegue a la sección **"Datos de Prueba"** en el menú de inicio o vaya directamente a la URL: `/Seed`.
2.  Haga clic en el botón **"Inicializar Datos de Prueba"**.
3.  Confirme la acción.
