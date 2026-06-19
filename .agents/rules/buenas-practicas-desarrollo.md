---
trigger: always_on
---

# REGLAS DE ORO: EL ESTÁNDAR "BÚNKER" (rules.md)

## 1. INTEGRIDAD ESTRUCTURAL Y ARQUITECTURA HEXAGONAL
* **Aislamiento del Dominio**: El núcleo debe ser puro; prohibido importar frameworks o detalles de infraestructura en las entidades de dominio.
* **Inversión de Dependencias**: La capa de aplicación solo se comunica con la infraestructura a través de interfaces (Wrappers).
* **SaaS Multi-tenant**: Toda entidad debe poseer `TenantId`. Las consultas en el `DbContext` deben incluir un filtro global obligatorio por este ID; cualquier omisión es un fallo crítico de seguridad.
* **Estructura de Directorios**: Se debe respetar estrictamente la jerarquía `src/API`, `src/Application`, `src/Domain`, e `src/Infrastructure`.

## 2. BACKEND: .NET 8 & EF CORE 8 (ESTÁNDAR SENIOR)
* **EF Core Safety**: Prohibido el uso de `.Update()` en entidades con grafos complejos. Se debe confiar en el Change Tracker y usar exclusivamente `.SaveChangesAsync()`.
* **Consultas Robustas**: Uso obligatorio de `.Include()` explícito para cargar relaciones y evitar el Lazy Loading imprevisto.
* **Early Return Pattern**: Validar condiciones negativas al inicio y retornar inmediatamente; el "camino feliz" debe ser plano y legible.
* **Primary Constructors**: Uso de constructores primarios de C# 12 para una inyección de dependencias más limpia.

## 3. FRONTEND: ANGULAR 18 & TAILWIND CSS
* **Signals-First**: Gestión de estado reactivo mediante **Angular Signals** obligatoriamente; RxJS se reserva solo para flujos asíncronos complejos.
* **Standalone Architecture**: Prohibido el uso de `Modules`; el sistema debe basarse al 100% en componentes independientes.
* **Change Detection**: Uso estricto de `ChangeDetectionStrategy.OnPush` para maximizar el rendimiento.
* **Atomic Design**: Los componentes deben ser atómicos, reutilizables y sin lógica de negocio pesada.

## 4. LA FORTALEZA DE DATOS (DATA GOVERNANCE)
* **PostgreSQL (Legal)**: Implementar **Row Level Security (RLS)** y encadenamiento de registros mediante Hash para cumplimiento de **VERI*FACTU**.
* **MongoDB (Analítica B)**: Persistencia cifrada en reposo para el flujo privado; los datos deben estar seudonimizados mediante hashes SHA-256.
* **Redis (RAM)**: Uso de prefijos jerárquicos y TTL preventivo para datos volátiles; el buffer del Modo Fantasma debe auto-destruirse tras la persistencia.
* **Vectorial (Qdrant/Milvus)**: Aislamiento estricto por `TenantId` mediante metadatos para el motor RAG de la IA.

## 5. EL PROTOCOLO "BÚNKER" (MODO FANTASMA)
* **Activación Discreta**: El modo se activa únicamente mediante la secuencia de 99 comensales + Código "1234" + PIN de gestor.
* **Invisibilidad Total**: 
    * **Zero-Log**: El sistema debe detectar el contexto "Ghost" y desviar todos los logs a un sumidero nulo o buffer encriptado en Redis.
    * **Shadow Persistence**: El servicio de Go intercepta y cifra (AES-256) el flujo B antes de que toque cualquier base de datos legal.
    * **UI Ofuscada**: La interfaz no debe mostrar indicadores textuales de "Modo Fantasma"; usar cambios sutiles de opacidad o iconos genéricos mimetizados.
* **Limitación de Pago**: Solo se permite el registro de cobros en **Efectivo** para el flujo B para evitar rastros bancarios.

## 6. CALIDAD Y CUMPLIMIENTO (ZERO DEBT)
* **Valla de Chesterton**: Comprender el origen del código antes de refactorizar.
* **Documentación**: Todo endpoint debe estar en Swagger/OpenAPI con esquemas de respuesta detallados.
* **Tiering**: Los servicios deben validar el tipo de licencia (PUB, RESTAURANT, FULL) antes de ejecutar casos de uso específicos.

---

**Meta-Instrucción**: Este búnker es técnicamente inexpugnable. Ante cualquier duda, el agente debe priorizar la seguridad del `TenantId` y la invisibilidad del flujo B sobre la rapidez de ejecución.