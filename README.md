# Software Hostelería V2 - Documentación Estructural y Contexto

Bienvenidos a la documentación central de **Software Hostelería V2**. Este documento está diseñado para proveer a cualquier desarrollador, arquitecto o stakeholder con el contexto completo, la arquitectura, el stack tecnológico y el estado actual del proyecto.

---

## 📅 1. Descripción del Proyecto y Funcionamiento

**Software Hostelería V2** es una solución de Punto de Venta (POS) SaaS (Software as a Service) de última generación, diseñada específicamente para el sector Horeca (Pubs, Restaurantes, Bares). 

### Función Principal
Proporciona una gestión integral de mesas, comandas, facturación y empleados, permitiendo a los comercios operar de forma legal, rápida y eficiente, mientras se adaptan a las normativas vigentes (Ley Antifraude / VeriFactu) y ofrecen capacidades de analítica avanzada.

### Funcionamiento y Flujo de Trabajo
1. **Multi-Tenant:** Un comercio se registra y se le asigna un `TenantId`. Toda la base de datos está particionada lógicamente por este ID. Un bar nunca podrá ver los datos de otro.
2. **Ciclo de Mesa:** Los camareros abren mesas, añaden productos (comandas) y cierran mesas generando un ticket o factura.
3. **Modo Fantasma (Ghost Mode):** Un flujo privado de analítica y facturación en efectivo puro. Se activa de manera secreta (ej. asignando 99 comensales y un código especial "1234" al abrir la mesa). Este modo evade los registros legales ordinarios, usando memoria RAM (Redis) y se cifra en frío (MongoDB) sin dejar rastro en la base principal.
4. **Venta al Comercio (Tiering):** El software se comercializa bajo un modelo de licencias restrictivas:
   - **PUB:** Bloquea franjas de día, permite solo Tardeo/Noche.
   - **RESTAURANT:** Bloquea franjas de noche (copas), habilitando Día/Tardeo.
   - **FULL:** Sin restricciones.

---

## 💻 2. Stack Tecnológico

El proyecto sigue los principios de la **Arquitectura Hexagonal**, asegurando que el dominio central de la lógica no dependa de frameworks externos.

- **Backend (API + Application + Domain + Infrastructure):** 
  - **C# / .NET 9:** Lenguaje tipado seguro y de alto rendimiento.
  - **Entity Framework Core (EF Core):** ORM principal para la capa de persistencia.
  - **Serilog:** Gestión estructurada de logs, segregando logs por días.
  - **xUnit, FluentAssertions, NSubstitute:** Stack de testing (Pruebas unitarias y de integración).

- **Frontend (WebApp):**
  - **Angular 18:** Framework SPA robusto, encargado de consumir la API. La UI es "tonta", solo dibuja lo que la lógica le permite.
  - **Tailwind CSS:** Para un estilizamiento atómico, responsivo y dinámico. Incluye un aspecto visual "Cyberpunk" para la interfaz.

- **Edge Service y Periféricos (EncryptionService):**
  - **Go (Golang):** Utilizado para interactuar con hardware de bajo nivel (impresoras térmicas). Además, se encarga del cifrado AES-256 de alta velocidad para encriptar los datos del Ghost Mode antes de mandarlos a la nube.

---

## 🗄️ 3. Bases de Datos: Tipos y Propósito

El sistema emplea persistencia políglota para resolver diferentes casos de uso con la máxima eficiencia:

1. **Relacional (SQLite / SQL Server / PostgreSQL):**
   - **Uso:** Persistencia principal (Master Data).
   - **Propósito:** Almacenar de forma ACID elementos como Tablas, Catálogos de Productos, Tickets legales, etc.

2. **Caché en Memoria y Buffer Volátil (Redis):**
   - **Uso:** Buffer de alta velocidad.
   - **Propósito:** Almacenar de forma temporal las comandas y operativa mientras el *"Modo Fantasma"* está activo, evitando escrituras en disco hasta que la mesa se cierra.

3. **Documental (MongoDB):**
   - **Uso:** Almacén de datos opacos.
   - **Propósito:** Recibir los datos del Modo Fantasma cifrados mediante Go. Almacena JSONs opacos indescifrables sin la llave privada.

4. **Vectorial (Qdrant / Milvus):**
   - **Uso:** Aislamiento vectorial para Inteligencia Artificial.
   - **Propósito:** Almacena embeddings anonimizados sobre los que una IA ejecuta RAG (Retrieval-Augmented Generation) para sugerir ahorros de mermas y optimización de stock por Tenant.

---

## 📊 4. Tablas de Base de Datos (Relacional)

Todas las entidades incluyen las columnas base: `Id` (Guid), `TenantId` (Guid), `CreatedAt`, `UpdatedAt`.

| Tabla | Descripción y Columnas Clave |
| :--- | :--- |
| **Mesa** | Punto físico de atención. **Columnas:** `Numero`, `Nombre`, `Estado` (Libre, Ocupada...), `Comensales`, `CodigoComando`, `HoraApertura`, `HoraCierre`, `EmpleadoId`. |
| **Producto** | Catálogo de venta. **Columnas:** `Nombre`, `Descripcion`, `Precio`, `FranjaDisponible`, `Orden`, `Activo`, `CodigoCorto`. |
| **Ticket** | Factura generada tras cerrar mesa, cumple Ley Antifraude. **Columnas:** `NumeroCorrelativo` (Auto-incremental), `MesaId`, `NumeroMesa`, `Total`, `TotalIVA`, `BaseImponible`, `MetodoPago`, `HashAnterior` (Trazabilidad), `HashActual` (Firma digital), `CodigoQR`, `Anulado`, `MotivoAnulacion`, `FechaEmision`. |
| **Categoria** | Agrupación de productos. **Columnas:** `Nombre`, `Orden`. |
| **ProductoCategoria** | Tabla intermedia N:M entre productos y categorías. **Columnas:** `ProductoId`, `CategoriaId`. |
| **Empleado** | Personal que atiende. **Columnas:** _Datos del trabajador, con seudonimización (Hash SHA-256) opcional para privacidad en operaciones A/B._ |
| **PedidoItem** / **Comanda** | Relación de productos solicitados por una mesa antes de convertirse en ticket. |
| **DeviceLicense** | Licencias por dispositivo hardware permitido para el tenant. |
| **OperationalSchedule** | Horarios operativos definidos que dictan la habilitación de franjas por licencia. |
| **BusinessProfile** | Perfil fiscal del establecimiento (1:1 por Tenant). **Columnas:** `RazonSocial`, `CifNif` (validado con regex español), `DireccionFiscal`, `CodigoPostal`, `Ciudad`, `Provincia`, `Pais`, `SerieFactura` (ej: F2026-), `SerieFacturaSimplificada` (ej: FS2026-), `IvaPorDefecto` (10% hostelería). |

---
## 🗂️ 5. Arquitectura de Base de Datos en el Código (Para Desarrolladores)

Para mantener la Arquitectura Hexagonal y la escalabilidad de nuestras persistencias políglotas, la interacción con las bases de datos está segregada estrictamente a través de las diferentes capas del proyecto. Es vital entender este mapeo:

### 📍 Capa de Entidades (Domain)
**Directorio principal:** `src/Domain/Entities/` y `src/Domain/Interfaces/`
*Aquí residen las definiciones puras (POCOs). Esta capa **no sabe** que existe SQL, Redis o MongoDB.*
- **`BaseEntity.cs` / `ITenantEntity.cs`**: Abstracciones base. Todo modelo que implemente `ITenantEntity` obliga estructuralmente al compilador a tener un `TenantId`, aislando a cada cliente.
- **`Mesa.cs`, `Producto.cs`, `Ticket.cs`**: Representan las Tablas Relacionales principales. Aquí se definen reglas de dominio y relaciones de navegación (ej. `ICollection<TicketLinea> Lineas`).
- **`IRepository<T>.cs` (Interfaces)**: Contratos que obligan a Infraestructura a proveer métodos estándar (`AddAsync`, `GetByIdAsync`, etc.) para interactuar con la DB sin acoplar código.

### 📍 Capa de Persistencia Relacional (Infrastructure/SQL)
**Directorio principal:** `src/Infrastructure/Persistence/` y `src/Infrastructure/Repositories/`
*Mapeo del Dominio hacia SQL Server/PostgreSQL/SQLite mediante Entity Framework Core 9.*
- **`ApplicationDbContext.cs`**: El núcleo de EF Core. **Importante:** Aquí se inicializan y gobiernan los _Global Query Filters_ (`HasQueryFilter`). Cualquier acceso directo desde el `DbContext` se filtra de base por el `TenantId` inyectado en la sesión del usuario.
- **`Repository<T>.cs`**: Implementación base del patrón repositorio generada por Inyección de Dependencias. Confía en el _Change Tracker_ de EF Core.
- **`LicenseRepository.cs`, `MesaRepository.cs`...**: Repositorios específicos que agregan sentencias ricas de datos. En el caso de `LicenseRepository` incluye métodos de nivel administrador como `IgnoreQueryFilters()` para modificar tenants remotamente.

### 📍 Capa de Persistencia Volátil y Documental (Infrastructure/NoSQL)
**Directorio principal:** `src/Infrastructure/ExternalServices/`
*Aquí residen las abstracciones del "Modo Fantasma" y almacenamientos no-relacionales (Memoria RAM & Documentos Cifrados).*
- **`RedisGhostStorage.cs`**: Implementa hacia memoria caché (`Redis`). Aísla la actividad de las comandas confidenciales para que fluyan fuera del disco transaccional SQL Legal de manera temporal y auto-destructible por TTL.
- **`MongoDBStorage.cs`**: Expone una fachada hacia `MongoDB`. Solo acepta escrituras cifradas asimétricamente y selladas en formato JSON/BSON tras el pago fantasma para propósitos analíticos internos.

### 📍 Orquestación, Migraciones y Semilla
**Directorio:** `src/API/Program.cs` y `src/Infrastructure/DependencyInjection.cs`
- En el arranque (`Program.cs`) se ejecuta el método **`MigrateAsync()`** o la creación si el entorno es virgen (ej. un Test de Integración SQLite Efímero).
- Tras instanciar la Base de Datos, se llama a **`DatabaseSeeder.cs`**, que expulsa los datos Mock y crea catálogos iniciales solo si la DB local está vacía.

---

## 📂 6. Estructura de Directorios (Raíz del Proyecto)

El código fuente está separado usando un particionamiento semántico clásico para arquitecturas hexagonales con Edge Services adjuntos.

```text
p:\programar\SoftwareHosteleriaV2\
├── .agents/                 # Workflows y reglas de agentes IA.
├── tests/                   # Base efímera local SQLite In-Memory. Integración total In-Memory cruzando las BDs.
├── src/                     # Código fuente integral.
│   ├── API/                 # (Presentation) - Controladores REST, Swagger, TenantMiddleware y DI.
│   ├── Application/         # (Application) - Casos de uso de negocio (Services), DTOs y Request Mappers.
│   ├── Domain/              # (Core Domain) - Entidades puras referenciadas por todos.
│   ├── EncryptionService/   # Microservicio en Go (AES-256 + Gestión HW Edge).
│   ├── Infrastructure/      # ApplicationDbContext, Repositories, Redis, MongoDB y Serilog.
│   └── WebApp/              # Angular 18 con Signals y Tailwind. Framework Standalone.
└── docker-compose.yml       # Orquestación de contenedores (BD dev, Redis).
```

---

## 🚀 7. Actualidad y Estado del Proyecto

Actualmente, el proyecto ha superado una rigurosa **Reestructuración y Auditoría Arquitectónica**, encontrándose en un modelo unipartito, hermético y de máxima estabilización.

- **Persistencias Aseguradas:** El acceso por *Tenants* y el aislamiento relacional cuentan con un blindaje por doble validación (Global Query Filters en Context + Repo Scopes). Solucionados cuellos de botella del *Change Tracker* nativo de Microsoft con `.NET 9`.
- **Capa Ghost Mode Blindada:** El modo privado opera nativamente sobre Redis/Mongo de manera ofuscada tanto en métricas como a nivel de visualización Angular (sin badges obvios ni alertas indiscretas) demandando para confirmarse internamente una "vía de 3 factores (Activación + 99Mesa + PIN Gestor). 
- **Application Services Extraídos:** No existen *"Fat Controllers"*. Los flujos lógicos (Licencias, Mesas, Ghost) viven aislados en `src/Application/Services/`.
- **Integración y Tests:** El proyecto cuenta con un sub-proyecto de Integración continua `HosteleriaWebApplicationFactory` sobre capas en memoria RAM (`SQLite :memory:`), interceptando todo tráfico simulado EF-Core y con un verde absoluto del 100% de la red de pruebas.

---

## 🏛️ 8. Módulo de Identidad Fiscal (VeriFactu — Stream A)

Implementación completa del cumplimiento de la **Ley Antifraude (Ley 11/2021)** y la normativa **VeriFactu** para el stream de facturación legal.

### Componentes del Módulo

| Componente | Capa | Responsabilidad |
| :--- | :--- | :--- |
| `BusinessProfile` | Domain | Entidad con datos fiscales del establecimiento (CIF/NIF validado con regex español, dirección, series de facturación, IVA por defecto). |
| `BillingService` | Application | Genera facturas con numeración correlativa sin saltos, encadenamiento de hashes SHA-256, estampado fiscal del `BusinessProfile` vigente y código QR de cotejo AEAT. |
| `BusinessProfileService` | Application | CRUD del perfil fiscal para el panel de configuración del Gerente. |
| `LegalService` | Application | Hash encadenado con formato VeriFactu: `NIF\|Serie\|NumFactura\|Fecha\|Total\|HashAnterior`. |
| `BusinessProfileController` | API | Endpoints REST `GET/PUT /api/business-profile`. |
| `SettingsComponent` | Frontend | Panel de configuración en `/configuracion` con Signals, OnPush y validación CIF/NIF. |

### Flujo de Facturación Legal

1. El **BillingService** obtiene el `BusinessProfile` vigente del tenant.
2. Calcula el **número correlativo** sin saltos.
3. Genera el **hash encadenado** con el hash del ticket anterior (Ley Antifraude).
4. **Estampa** los datos fiscales del `BusinessProfile` como snapshot inmutable en el ticket.
5. Genera el **código QR** con la URL de cotejo de la AEAT.
6. Persiste el ticket legal en PostgreSQL.

### Aislamiento Stream A / Stream B

> **REGLA CRÍTICA:** El `SystemDiagnosticService` (Stream B) **NUNCA** tiene acceso a `BusinessProfile`, `IBillingService` ni a ningún dato fiscal. La separación es estructural: no existe inyección de dependencias cruzada entre los servicios de facturación legal y el sistema de diagnóstico.
