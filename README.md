# Software Hostelería V2

Punto de Venta (POS) SaaS de última generación para el sector Horeca, con soporte nativo para operativas legales y analítica avanzada.

## 🚀 Inicio Rápido

**Requisitos:** .NET 9 SDK, Node 22+, Docker, Go.

1. **Levantar infraestructura local:**
   ```bash
   docker-compose up -d
   ```
2. **Ejecutar Backend (.NET):**
   ```bash
   cd src/API
   dotnet run
   ```
3. **Ejecutar Frontend (Angular):**
   ```bash
   cd src/WebApp
   npm install
   npm start
   ```

## 💻 Stack Tecnológico

- **Backend:** C# / .NET 9, Entity Framework Core, Serilog, xUnit / FluentAssertions
- **Frontend:** Angular 18 (Standalone, Signals), Tailwind CSS
- **Bases de Datos:** PostgreSQL (Legal/Master), Redis (Caché/Ghost), MongoDB (Documental B), Qdrant/Milvus (IA Vectorial)
- **Edge / Hardware:** Go (Golang) para interactuar con periféricos y cifrado AES de alta velocidad

## 🏛️ Arquitectura a simple vista

El proyecto sigue los principios de **Arquitectura Hexagonal**, asegurando que el dominio central de la lógica no dependa de frameworks externos. Está estructurado en capas claras: `Domain` dicta las reglas puras; `Application` orquesta los casos de uso y la seguridad por Tenant; `Infrastructure` maneja persistencias políglotas (SQL, Redis, Mongo); `API` expone los endpoints; y `WebApp` ofrece una interfaz "tonta" que solo dibuja lo permitido. Finalmente, `Edge_Go` gestiona hardware de bajo nivel y cifrado.

## 📂 Estructura de Directorios

```text
src/
├── API/                    # Controladores REST, Middleware y DI
├── Application/            # Casos de uso (Services), DTOs y Mappings
├── Domain/                 # Entidades puras y reglas de negocio
├── Edge_Go/                # Microservicio en Go (hardware y cifrado AES)
├── Infrastructure/         # Persistencia SQL/NoSQL y Serilog
└── WebApp/                 # Frontend en Angular 18 + Tailwind
```

## 🔑 Conceptos Clave

- **Multi-Tenant:** Particionado lógico de datos (por `TenantId`). Aislamiento total entre clientes de la plataforma.
- **Licenciamiento (Tiering):** Modelos restrictivos de uso (PUB, RESTAURANT, FULL) que habilitan o bloquean franjas horarias y módulos funcionales.
- **VeriFactu (Stream A):** Cumplimiento total de la Ley Antifraude con generación de hashes encadenados, códigos QR y facturas inmutables.
- **Modo Fantasma (Stream B):** Flujo alternativo secreto cifrado. Utiliza memoria RAM (Redis) y persistencia en frío (MongoDB) sin impactar registros legales.

## 📚 Documentación Profunda

Para entender el negocio, la lógica subyacente y las reglas de los agentes de IA, revisa:

- [Contexto del Dominio (Ghost Mode, VeriFactu, etc.)](skills/context.md)
- [Reglas y Workflows de Agentes IA](.agents/)

## 🚀 Actualidad y Estado del Proyecto

Actualmente, el proyecto ha superado una rigurosa **Reestructuración y Auditoría Arquitectónica**, encontrándose en un modelo unipartito, hermético y de máxima estabilización.

- **Persistencias Aseguradas:** El acceso por *Tenants* y el aislamiento relacional cuentan con un blindaje por doble validación (Global Query Filters en Context + Repo Scopes). Solucionados cuellos de botella del *Change Tracker* nativo de Microsoft con `.NET 9`.
- **Capa Ghost Mode Blindada:** El modo privado opera nativamente sobre Redis/Mongo de manera ofuscada tanto en métricas como a nivel de visualización Angular (sin badges obvios ni alertas indiscretas) demandando para confirmarse internamente una "vía de 3 factores (Activación + 99Mesa + PIN Gestor). 
- **Application Services Extraídos:** No existen *"Fat Controllers"*. Los flujos lógicos (Licencias, Mesas, Ghost) viven aislados en `src/Application/Services/`.
- **Integración y Tests:** El proyecto cuenta con un sub-proyecto de Integración continua `HosteleriaWebApplicationFactory` sobre capas en memoria RAM (`SQLite :memory:`), interceptando todo tráfico simulado EF-Core y con un verde absoluto del 100% de la red de pruebas.
