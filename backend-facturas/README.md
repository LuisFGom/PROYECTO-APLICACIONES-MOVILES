# PuntoVenta — Backend API (Facturas)

API REST **ASP.NET Core 8** — MediatR, Entity Framework Core, **PostgreSQL**, JWT.

| Recurso | URL |
|---------|-----|
| Repositorio | https://github.com/bviteri6442/backend-facturas |
| Frontend web | https://github.com/bviteri6442/frontend-web-facturas |

---

## Requisitos

| Herramienta | Versión |
|-------------|---------|
| .NET SDK | 8.0 o superior |
| PostgreSQL | 14+ (local, Railway Postgres o Supabase) |

---

## Base de datos: ¿PostgreSQL local o Supabase?

| Criterio | PostgreSQL local | Supabase (gratis) |
|----------|------------------|-------------------|
| Costo | Gratis en tu PC | Plan free (límites de almacenamiento/conexiones) |
| Quién puede usarlo | Solo tu máquina (o red local) | Cualquiera con internet (ideal para compartir repo + Railway) |
| Configuración | Instalar PostgreSQL en Windows | Crear proyecto en [supabase.com](https://supabase.com) |
| Despliegue Railway | Necesitas BD en la nube igualmente | Misma BD para local y producción (recomendado) |
| Migraciones EF | Se aplican al arrancar la API | Igual |

**Recomendación**

- **Solo tú desarrollando en una PC:** PostgreSQL local (`PuntoVentaDb`) es rápido y simple.
- **Compartir con otra persona o desplegar en Railway:** usa **Supabase** (o **PostgreSQL de Railway**). Así no dependen de tu PC encendida.

Puedes empezar en local y más tarde copiar la connection string de Supabase en `appsettings.Development.json` y en Railway.

---

## Opción A — PostgreSQL local

### 1. Instalar y crear la base

- PostgreSQL en `localhost:5432`.
- Crea la base (en pgAdmin o `psql`):

```sql
CREATE DATABASE "PuntoVentaDb";
```

### 2. Configuración de la API

```powershell
cd PuntoVenta.Api
copy appsettings.Development.example.json appsettings.Development.json
```

Edita `appsettings.Development.json` (este archivo **no** va a Git):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=PuntoVentaDb;Username=postgres;Password=TU_PASSWORD",
    "EjemploConnection": ""
  },
  "JwtSettings": {
    "SecretKey": "ClaveLocalDesarrolloDeAlMenos32CaracteresParaJWT123456",
    "ExpirationHours": 24
  }
}
```

En tu entorno de prueba suele ser usuario `postgres` y contraseña la que definiste al instalar.

### 3. Ejecutar la API

```powershell
cd PuntoVenta.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

- HTTP: `http://localhost:56398`
- HTTPS / Swagger: `https://localhost:56397/swagger`

Al iniciar, EF Core aplica **migraciones** automáticamente si están configuradas en `Program.cs`.

### 4. Datos de prueba

Si la BD está vacía, crea usuarios desde el registro del frontend o con scripts de seeding que tengas en el proyecto.

| Correo | Contraseña (ejemplo) |
|--------|----------------------|
| `admin@test.com` | `Password123!` |

---

## Opción B — Supabase (gratuito)

### 1. Crear proyecto

1. [supabase.com](https://supabase.com) → **New project**.
2. Anota la **contraseña** de la base (solo se muestra al crear).
3. Ve a **Project Settings** → **Database**.

### 2. Connection string

En **Connection string** → modo **URI** o **.NET**, copia los datos. Formato típico para Npgsql:

```text
Host=db.XXXXXXXX.supabase.co;Port=5432;Database=postgres;Username=postgres;Password=TU_PASSWORD_SUPABASE;SSL Mode=Require;Trust Server Certificate=true
```

### 3. Usar en local

Pega esa cadena en `appsettings.Development.json` → `ConnectionStrings:DefaultConnection`.

```powershell
cd PuntoVenta.Api
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run
```

La primera vez creará tablas vía migraciones. Si ya tenías datos en local, son bases distintas (export/import manual si los necesitas).

### 4. Usar en Railway (producción)

En el servicio **backend-facturas** en Railway → **Variables**:

| Variable | Valor |
|----------|--------|
| `ConnectionStrings__DefaultConnection` | La misma connection string de Supabase |
| `JwtSettings__SecretKey` | Clave nueva, mínimo 32 caracteres |
| `JwtSettings__ExpirationHours` | `24` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

En .NET, `__` (doble guion bajo) equivale a sección anidada en JSON.

---

## Opción C — PostgreSQL en Railway

1. En el mismo proyecto Railway → **Add Plugin** → **PostgreSQL**.
2. Railway crea la variable `DATABASE_URL` o `POSTGRES_URL`.
3. Convierte a formato Npgsql si hace falta, o usa la variable que documente Railway para .NET.

Ejemplo de variable personalizada:

```text
ConnectionStrings__DefaultConnection=Host=...;Port=...;Database=railway;Username=...;Password=...;SSL Mode=Require
```

---

## Subir este proyecto a GitHub (primer push)

Ejecuta **dentro de la carpeta `backend`**:

```powershell
cd "d:\TRABAJOSCLASES\Proyecto Final\App_Movil_Carrito\backend"

git init
git add .
git commit -m "Initial commit: API PuntoVenta ASP.NET Core 8"
git branch -M main
git remote add origin https://github.com/bviteri6442/backend-facturas.git
git push -u origin main
```

Actualizaciones posteriores:

```powershell
git add .
git commit -m "Descripción del cambio"
git push origin main
```

**No subas secretos:** `appsettings.Development.json` está en `.gitignore`. No pongas contraseñas reales en `appsettings.json` en el repo.

---

## Despliegue del backend en Railway

### 1. Conectar repo

1. [railway.app](https://railway.app) → **New Project** → **Deploy from GitHub**.
2. Repo: **`backend-facturas`**.
3. Root: `/` (raíz del repo, donde está el `Dockerfile`).

### 2. Variables de entorno (mínimas)

| Variable | Descripción |
|----------|-------------|
| `ConnectionStrings__DefaultConnection` | Supabase, Railway Postgres o tu BD en la nube |
| `JwtSettings__SecretKey` | Clave JWT segura (32+ caracteres) |
| `JwtSettings__ExpirationHours` | `24` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

Railway inyecta `PORT`; el `Dockerfile` escucha en ese puerto.

### 3. Archivos de despliegue

- `Dockerfile` — build y publicación .NET 8.
- `railway.toml` — builder Docker y healthcheck en `/swagger`.

### 4. Dominio público

**Settings** → **Networking** → **Generate Domain**.  
URL ejemplo: `https://backend-facturas-production.up.railway.app`

Swagger: `https://TU-DOMINIO/swagger`  
API base para el front: `https://TU-DOMINIO/api`

### 5. Conectar el frontend web

En el repo **frontend-web-facturas**, variable de build:

```env
VITE_API_BASE_URL=https://TU-DOMINIO.up.railway.app/api
```

Vuelve a desplegar el front después de cambiar esa variable.

---

## Solución y proyectos

Abre `PuntoVenta.sln` en la raíz de `backend/`.

| Proyecto | Rol |
|----------|-----|
| `PuntoVenta.Api` | API HTTP |
| `PuntoVenta.Application` | CQRS / MediatR |
| `PuntoVenta.Domain` | Entidades |
| `PuntoVenta.Infrastructure` | EF, repositorios, migraciones |

---

## CORS

En desarrollo la API suele permitir cualquier origen. En producción, restringe al dominio del frontend Railway cuando sea posible.

---

## Resumen rápido para otra persona

1. Clonar **backend-facturas** y **frontend-web-facturas**.
2. Tener connection string (Supabase recomendado si no comparten tu PC).
3. `appsettings.Development.json` en el backend + `dotnet run`.
4. `.env.local` en el front con `VITE_API_BASE_URL` apuntando a la API.
5. `npm install` + `npm run dev` en el front.
6. Abrir `/login.html`.

No necesitan el repo móvil para el panel web.
