# Gasolineras de Asturias

Práctica final de Servicios Web. Máster en Ingeniería Web, curso 2026-27.

Vídeo de la presentación: **[pendiente: enlace]**

## 1. Reparto de tareas

**[Pendiente: revisar]**

| Integrante | Partes en las que ha trabajado | Responsabilidades |
|---|---|---|
| Raúl Antuña Suárez | | |
| Manuel García Baldó | | |

## 2. El problema

El precio del combustible cambia de una estación a otra, incluso dentro del mismo municipio. El Ministerio publica los datos, pero como un único listado pensado para que lo lea un programa: no permite guardar estaciones ni corregir datos, y obliga a filtrar en el cliente.

Objetivos:

- Consultar las estaciones de Asturias filtrando por texto, municipio y combustible, y ordenando por precio.
- Permitir a cada usuario guardar sus estaciones habituales.
- Permitir a un administrador mantener estaciones, municipios, combustibles y usuarios.
- Dejar registro de la actividad de los servicios.

| Quién interviene | Qué necesita |
|---|---|
| Visitante | Buscar y comparar sin registrarse |
| Usuario registrado | Guardar favoritas |
| Administrador | Corregir datos, gestionar usuarios y revisar logs |
| Ministerio (sistema externo) | Es el origen de los datos |

Casos de uso principales: buscar estaciones, ver el detalle de una estación, registrarse e iniciar sesión, gestionar favoritas, dar de alta o modificar estaciones, gestionar usuarios y consultar logs.

Usamos servicios web porque los mismos datos los pueden consumir clientes distintos (hoy una web, mañana una aplicación móvil u otro sistema), porque la autenticación y el registro de actividad se reutilizan entre servicios y porque la fuente de datos ya es un servicio web.

## 3. Arquitectura

### 3.1. Componentes y despliegue

![Diagrama de arquitectura](arquitectura.png)

### 3.2. Responsabilidades

| Componente | Tipo | Qué hace | Por qué está separado |
|---|---|---|---|
| Api | REST | Estaciones, precios, municipios, combustibles y favoritas | Es el dominio del problema |
| Auth | SOAP (CoreWCF) | Registro, login, validación de tokens y gestión de usuarios | Es el único que conoce contraseñas y la clave de firma |
| Logging | REST | Recibe y consulta las entradas de log | Centraliza el registro y su fallo no debe afectar al resto |
| Web | Vue 3 | Cliente. Un proxy YARP reenvía `/api` a la Api | El navegador solo habla con un origen, sin CORS |

Cada servicio tiene su base de datos y ninguno accede a la de otro.

Auth es SOAP porque son operaciones (Login, ValidateToken, ChangeRole) más que recursos, y el WSDL fija el contrato entre servicios. El resto es REST porque trabaja con recursos (estaciones, favoritas, logs) sobre los que encajan los métodos y códigos de HTTP.

### 3.3. Validación de una petición

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as Api
    participant S as Auth
    participant L as Logging

    C->>A: POST /api/v1/auth/login
    A->>S: Login (SOAP)
    S-->>A: JWT (1 hora)
    A-->>C: token

    C->>A: POST /api/v1/gas-stations (Bearer)
    A->>S: ValidateToken (SOAP)
    alt token válido y rol Admin
        S-->>A: usuario y rol
        A-->>C: 201 Created
    else token no válido
        S-->>A: IsValid = false
        A-->>C: 401
    else Auth no responde
        A-->>C: 503
    end
    A--)L: POST /api/logs (en segundo plano)
```

### 3.4. Datos

```mermaid
erDiagram
    Municipio ||--o{ EstacionDeServicio : tiene
    EstacionDeServicio ||--o{ PrecioCombustible : registra
    Combustible ||--o{ PrecioCombustible : de
    EstacionDeServicio ||--o{ Favorito : "marcada en"
```

Este es el modelo de la Api. Auth guarda `User` y Logging guarda `Log`. `Favorito` referencia al usuario solo por su identificador, porque el usuario vive en Auth; al borrar un usuario desde la Api se borran también sus favoritas.

### 3.5. Interfaces

| Método y ruta (Api, bajo `/api/v1`) | Acceso |
|---|---|
| `POST auth/register`, `POST auth/login` | Público |
| `GET gas-stations`, `GET gas-stations/{id}` | Público |
| `POST`, `PUT`, `DELETE gas-stations` | Admin |
| `GET municipalities`, `GET fuels` | Público |
| `POST`, `PATCH`, `DELETE municipalities`; `PATCH`, `DELETE fuels` | Admin |
| `GET`, `POST`, `DELETE users/favourites/gas-stations` | Usuario |
| `GET users/me` | Usuario |
| `GET users`, `PATCH users/{id}/role`, `DELETE users/{id}` | Admin |
| `GET logs` | Admin |

Los listados se paginan (`page`, `limit` hasta 100) y los errores se devuelven como `application/problem+json`.

Auth expone `Register`, `Login`, `ValidateToken`, `ListUsers`, `ChangeRole` y `DeleteUser`. Logging expone `POST /api/logs` (con API key) y `GET /api/logs` (Admin). Api y Logging publican OpenAPI y Swagger UI; Auth publica WSDL. Los tres tienen `/health`.

### 3.6. Seguridad

- Contraseñas guardadas con el `PasswordHasher` de ASP.NET Core.
- JWT firmado con HMAC-SHA256, con emisor, destinatario y caducidad de una hora. Solo Auth tiene la clave.
- El rol se lee de la base de datos en cada validación, así que un cambio de rol o un borrado se aplica al momento.
- Tras cinco logins fallidos la cuenta queda bloqueada cinco minutos. El contador está en memoria.
- Para enviar logs cada servicio usa su propia API key.
- Entre servicios solo se acepta un certificado válido o el compartido del despliegue.
- La web envía CSP, `X-Frame-Options` y `X-Content-Type-Options`.
- Las bases de datos no publican puertos y los secretos van en `.env`, fuera del repositorio.

Limitaciones: los puertos HTTP de los servicios siguen publicados para facilitar las pruebas, y el token se guarda en `localStorage`.

### 3.7. Errores y tolerancia a fallos

| Situación | Comportamiento |
|---|---|
| Auth caído | Las operaciones con token responden 503; las consultas públicas siguen funcionando |
| Logging caído | Las peticiones no se retrasan. El envío se reintenta tres veces y después se descarta |
| Ministerio caído en la carga inicial | Se reintenta cada minuto |
| Base de datos arrancando | Compose espera a que esté sana y EF reintenta los fallos transitorios |

Cada petición lleva un `X-Correlation-ID` que la Api propaga a Auth y que aparece en los logs.

Los datos del Ministerio se cargan una sola vez, cuando la base de datos está vacía. Es una decisión nuestra; los precios posteriores los actualiza un administrador. Al editar una estación solo se registran con la fecha del día los precios que cambian.

## 4. Verificación

Las pruebas de integración (`tests/IntegrationTests`) arrancan Api, Auth y Logging como procesos reales, con SQLite, datos fijos y HTTPS entre ellos.

```
dotnet test tests/IntegrationTests
dotnet run --project tests/SearchChecks
cd MIW.WS.TrabajoFinal.Web && npm test
```

| Caso | Resultado esperado y obtenido |
|---|---|
| Buscar por municipio y combustible ordenando por precio | Dos estaciones, la más barata primero |
| Paginación, orden o filtro no válidos; recurso inexistente | 400 o 404 con ProblemDetails |
| Registro con email repetido o contraseña corta | 409 y 400 |
| Cinco logins fallidos | 401 y después 429 |
| Alta de estación sin token, con token alterado o sin rol | 401, 401 y 403 |
| Alta, modificación y baja como administrador | 201, 200, 204 y después 404 |
| Borrar un municipio con estaciones | 409 |
| Editar una estación cambiando un precio | Solo ese precio toma la fecha de hoy |
| Alta de estación sin coordenadas | 400 |
| Añadir dos veces una favorita y borrar el usuario | 201, 200 y el token deja de valer |
| Seguir una petición en los logs | El identificador aparece en Api y en Auth |
| Enviar logs sin API key o con nivel inventado | 401 y 400 |
| WSDL y operación SOAP sin token | Contrato publicado y SOAP Fault |
| Auth caído | 503; el listado público responde 200 |
| Logging caído | Login y perfil en menos de 3 segundos |
| Auth con otro certificado | La Api lo rechaza y responde 503 |

Resultado del 12/12/2026: 23 pruebas de integración, 17 casos de búsqueda y 9 pruebas de la web, todas correctas. En la primera ejecución de las de integración falló una que no se volvió a reproducir.

**[Pendiente: comprobar el despliegue con Docker Compose y SQL Server, y revisar la web en el navegador]**

## 5. Instalación y despliegue

Necesario: Docker con Compose v2 y OpenSSL. Para compilar o probar fuera de Docker, .NET SDK 9 o posterior con el runtime 9, y Node 22. Los contenedores de SQL Server son `linux/amd64` (emulados en equipos ARM) y hay tres, así que conviene dar a Docker al menos 8 GB de memoria.

1. Crear el certificado en la raíz del proyecto:

```
openssl req -x509 -newkey rsa:2048 -nodes -days 365 -subj "/CN=localhost" -keyout key.pem -out cert.pem
openssl pkcs12 -export -out certificate.pfx -inkey key.pem -in cert.pem -passout pass:secreto
chmod 644 certificate.pfx
```

2. Copiar `.env.example` a `.env` y rellenarlo. `openssl rand -hex 32` sirve para las claves. La contraseña de SQL Server necesita mayúsculas, minúsculas, números y símbolos.
3. Arrancar con `docker compose up --build -d`.

| Qué | Dirección |
|---|---|
| Web | https://localhost |
| Swagger de la Api | http://localhost:9092/swagger |
| WSDL de Auth | http://localhost:9091/AuthService.svc?wsdl |
| Swagger de Logging | http://localhost:9090/swagger |

Datos de prueba: el administrador es el definido en `ADMIN_EMAIL` y `ADMIN_PASSWORD`. Los usuarios normales se crean desde la web. El fichero `MIW.WS.TrabajoFinal.Api.http` tiene peticiones de ejemplo.

| Problema | Solución |
|---|---|
| Error al montar `certificate.pfx` | El fichero no existe en la raíz o `CERTIFICATE_PATH` apunta a otro sitio |
| SQL Server no llega a estar sano | Contraseña poco compleja o falta de memoria en Docker |
| La lista de estaciones sale vacía | La carga inicial depende del Ministerio; mirar `docker compose logs api` |
| Puerto 80 o 443 ocupado | Cambiar el mapeo del servicio `web` en `compose.yaml` |
| El navegador avisa del certificado | Es autofirmado; aceptar la excepción |

## 6. Referencias y uso de IA generativa

Fuentes: [API de precios de carburantes del Ministerio](https://energia.serviciosmin.gob.es/ServiciosRESTCarburantes/PreciosCarburantes/help) y documentación de ASP.NET Core, Entity Framework Core y CoreWCF.

Bibliotecas: CoreWCF, Entity Framework Core, System.ServiceModel, YARP, RestSharp, Newtonsoft.Json, Swashbuckle, Vue 3, Vue Router, TanStack Table, Vite y xUnit.

Uso de IA generativa:

| Herramienta | En qué se ha usado | Cómo se ha revisado |
|---|---|---|
| Claude Code | Revisión frente al enunciado; cambios de seguridad, tolerancia a fallos, logs y OpenAPI; pruebas de integración; simplificación de textos de la web; borrador de este documento y sus diagramas | Compilación y pruebas automáticas. Se descartó la sincronización periódica de precios que propuso, para mantener la carga única |
| **[Pendiente: otras herramientas usadas antes]** | | |

**[Pendiente: explicar qué revisó y corrigió el grupo]**
