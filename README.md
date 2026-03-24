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
  - **C# / .NET 8:** Lenguaje tipado seguro y de alto rendimiento.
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

---

## 📂 5. Estructura de Directorios (Raíz del Proyecto)

El proyecto está separado principalmente en la carpeta `src/`.

```text
p:\programar\SoftwareHosteleriaV2\
├── .agents/                 # Workflows y reglas de agentes IA.
├── .git/                    # Repositorio Git local.
├── logs/                    # Logs generacionales (ej. archivo .txt de Serilog en backend).
├── tests/                   # Pruebas Unitarias y de Integración centralizadas.
├── src/                     # Código fuente integral.
│   ├── API/                 # Capa de entrada. Configuración, Dependency Injection, Serilog, Middlewares de multi-tenancy.
│   ├── Application/         # Capa de casos de uso (CQRS, Services) - Intermediario entre API y Dominio.
│   ├── Domain/              # Núcleo del ecosistema. Entidades principales puras (Mesas, Tickets, Productos), Interfaces, Exceptions.
│   ├── EncryptionService/   # Microservicio en Go (main.go). Gestión de impresiones e inyección criptográfica Edge.
│   ├── Infrastructure/      # Capa de salida. ApplicationDbContext (EF Core), integraciones externas. 
│   └── WebApp/              # Interfaz de usuario SPA desarrollada en Angular 18 (Capa Tonta - visualiza datos).
└── docker-compose.yml       # Orquestación de infraestructura local (BDs de desarrollo, Redis, etc.)
```

---

## 🚀 6. Actualidad y Estado del Proyecto

Actualmente, el proyecto se encuentra en una fase de estabilización arquitectónica avanzada (**Fase de Desarrollo Activa**).

- **Backend:** Se han sentado con éxito las bases de la arquitectura hexagonal, el middleware `TenantMiddleware` para el particionamiento de datos, y el sistema de trazabilidad anti-fraude (Hashes en cascada en la entidad `Ticket`). Se acaba de implementar una solución estructurada de logs con **Serilog** y se encuentran depurando detalles en pruebas de integración (xUnit) respecto a dependencias externas.
- **Microservicios (Go):** Preparado el `EncryptionService` listos para manejar los escenarios de conectividad en el borde.
- **Frontend:** Angular 18 está inicializado y estructurado, en proceso de integración visual y solución de ajustes de hojas de estilo (CSS Cyberpunk y configuraciones en `angular.json`).
- **DevOps y Control de Calidad:** La prioridad más reciente es asentar las baterías de test de `App/Tests` para garantizar fiabilidad en la generación de logs, comprobaciones de tickets y operativa de Mesa (Test Error Logs).

*Documento generado autómaticamente basados en las reglas de sistema (Regla I - VIII).*
