---
trigger: always_on
---

# 📜 LA DIRECTIVA PRIMORDIAL: REGLAS DEL SISTEMA (rules.md)

## I. INTEGRIDAD ESTRUCTURAL (THE BACKBONE)
- **Arquitectura Hexagonal:** El dominio debe estar totalmente aislado; las entidades no deben tener dependencias de infraestructura.
- **Separación Estricta de Responsabilidades (SoC):** La UI es "tonta" (solo muestra datos) y la lógica de negocio es "ciega" (no sabe cómo se muestran).
- **Agnosticismo de Dependencias:** Toda librería externa (Redis, EF Core, Stripe) debe consumirse a través de un "Wrapper" o interfaz intermedia para facilitar sustituciones futuras.
- **SaaS Multi-tenant:** Cada tabla en SQL debe incluir `TenantId`, y todas las consultas deben filtrarse globalmente por este identificador para garantizar el aislamiento entre bares.

## II. REGLAS DE CODIFICACIÓN Y LÓGICA (C# .NET)
- **Entity Framework Core:** 
    - Prohibido el uso de `.Update()` en entidades con colecciones (como `Mesa.Items`) para evitar errores de concurrencia optimista.
    - Confiar en el Change Tracker de EF Core y usar exclusivamente `.SaveChangesAsync()`.
    - Usar `.Include()` de forma explícita para cargar relaciones de datos.
- **Protocolo Early Return:** 
    - Validar condiciones negativas primero y retornar para mantener el "camino feliz" del código plano y legible.
- **Seudonimización:** 
    - Los nombres de empleados en el flujo de datos "B" deben transformarse en un Hash SHA-256 antes de su persistencia.

## III. MODO FANTASMA Y FLUJO PRIVADO (GHOST MODE)
- **Activación:** Solo se activa si `comensales == 99` y el `codigoComando == "1234"`.
- **Dual-Stream Logging:** 
    - Operaciones Legales: Logs estándar visibles para auditoría.
    - Operaciones Fantasma: Prohibido usar logs de sistema o consola; las métricas deben redirigirse a un buffer volátil en Redis.
- **Persistencia Volátil:** Los datos del Modo Fantasma viven en Redis (RAM) durante la operación y se mueven cifrados (AES-256) a MongoDB al cerrar la mesa, eliminando cualquier rastro en Redis inmediatamente después.

## IV. CUMPLIMIENTO LEGAL (VERI*FACTU)
- **Inalterabilidad:** Implementar encadenamiento de registros mediante Hash (Ticket anterior + Ticket actual) para cumplir con la Ley Antifraude.
- **Trazabilidad:** Registro obligatorio de eventos de creación, modificación y anulación sin posibilidad de borrado sin rastro.
- **Facturación:** Generación obligatoria de código QR y numeración correlativa para todos los tickets legales.
- **Pagos:** El software nunca debe procesar ni almacenar datos de tarjetas (PCI DSS); los cobros en Modo Fantasma son exclusivamente en efectivo.

## V. COMPONENTE GO (EDGE & PERFORMANCE)
- **Gestión de Hardware:** Los servicios de impresión térmica y periféricos deben escribirse en Go para garantizar baja latencia y alta disponibilidad.
- **Cifrado de Alta Velocidad:** Go se encargará del cifrado AES-256 de los datos de analítica privada antes de su envío a la nube.

## VI. INTELIGENCIA ARTIFICIAL (RAG PRIVADO)
- **Aislamiento Vectorial:** Los datos para la IA deben estructurarse en una base de datos vectorial (Qdrant/Milvus) aislada por metadatos de `TenantId`.
- **Entrenamiento:** La IA debe realizar RAG (Retrieval-Augmented Generation) sobre datos anonimizados para ofrecer recomendaciones de stock y merma sin comprometer la privacidad.

## VII. UI/UX: DISEÑO ATÓMICO
- **Tokenización Semántica:** Prohibido el uso de valores hardcodeados; usar variables de diseño (ej: `Spacing.Large`, `Colors.BrandPrimary`).
- **Resiliencia de Estados:** Todo componente visual debe manejar estados de: Cargando (Loading), Error, Vacío (Empty) y Desbordamiento.

## VIII. LÓGICA DE LICENCIAMIENTO (TIERING)
- **Validación de Capacidad:** El `TenantContext` debe inyectar el `LicenseType` (PUB, RESTAURANT, FULL).
- **Restricción de Franjas:** - Licencia **PUB**: Bloquear acceso a franja "Día". Solo permite "Tardeo" y "Noche".
    - Licencia **RESTAURANT**: Bloquear acceso a franja "Noche" (modo copas/botellas). Permite "Día" y "Tardeo".
    - Licencia **FULL**: Acceso total sin restricciones.
- **Filtrado de UI/API:** Los servicios de productos deben filtrar el catálogo basándose en los módulos habilitados por la licencia para ahorrar memoria y ancho de banda.

---
**Meta-Instrucción de Auto-Corrección:** Antes de entregar cualquier código, el sistema verificará que no rompa la Arquitectura Hexagonal ni ignore los filtros de Multi-tenancy definidos en esta directiva.
