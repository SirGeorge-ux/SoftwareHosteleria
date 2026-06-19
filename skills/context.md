# **🗺️ MAPA DE CONTEXTO TÉCNICO: SaaS HOSTELERÍA INTELIGENTE**

## 1. VISIÓN ESTRATÉGICA Y LICENCIAMIENTO
El sistema es un SaaS Multi-tenant escalable. El acceso a las funcionalidades está determinado por el tipo de licencia contratada por el Tenant: 

| Licencia | Enfoque | Modos Disponibles | Módulos Activos |
| :--- | :--- | :--- | :--- |
| **PUB** | Gestión de barra y copas rápida. | Tardeo, Noche. | Barra, Comandas rápidas, Modo Fantasma. |
| **RESTAURANT** | Gestión de sala y cocina. | Día, Tardeo. | Mesas, Cocina avanzada, Stock, Merma. |
| **FULL** | Gestión integral. | Día, Tardeo, Noche. | Todos los módulos + IA Predictiva. |

---

## **2\. STACK TECNOLÓGICO Y LENGUAJES**

* **Backend Principal:** .NET 9 / C\# (Arquitectura Hexagonal).  
* **Componente Edge/Hardware:** Go (Binarios ligeros para periféricos y cifrado de alta velocidad).  
* **Base de Datos Transaccional (Legal):** PostgreSQL con Entity Framework Core.  
* **Base de Datos de Analítica (Privada):** MongoDB (Persistencia cifrada de datos B).  
* **Capa de Alta Velocidad/RAM:** Redis (Estado de mesas y buffers de log invisibles).  
* **IA Local:** Ollama/vLLM corriendo Llama 3 o Mistral (RAG Privado).  
* **Cloud & Storage:** Hetzner/OVH (Compute) y Cloudflare R2 (S3 compatible para backups).

---

## **3\. ARQUITECTURA: HEXAGONAL & CLEAN ARCHITECTURE**

### 📁 Organización de Dominios
- **`SoftwareHosteleria.Domain`:** Entidades base (`Mesa`, `Producto`, `Ticket`) y lógica de franjas horarias. 
- **`SoftwareHosteleria.Application`:** Servicios que validan la licencia del Tenant antes de ejecutar acciones (ej: `MesaService` no permite abrir mesa en franja "Día" si la licencia es PUB). 
- **`SoftwareHosteleria.Infrastructure`:** Repositorios con filtros de `TenantId` y adaptadores para Go/Redis.

El proyecto se divide en cuatro capas para garantizar que la lógica de negocio sea inmune a cambios tecnológicos:

### **📁 Estructura de Carpetas**

Plaintext

src/

├── Domain/                 # El corazón: Entidades, Excepciones de negocio e Interfaces de Repositorio.

├── Application/            # Casos de uso: Servicios, DTOs y Mappings. Orquesta el flujo de datos.

├── Infrastructure/         # Implementaciones: DbContext, Repositorios SQL/NoSQL, Redis y Clientes de API.

├── API/                    # Puntos de entrada: Controllers, Middleware de autenticación y Swagger.

└── Edge_Go/                # Servicios en Go para hardware y pre-procesamiento de datos cifrados.

---

## **4\. EL MOTOR "GHOST MODE" (PROTOCOLOS DE OPACIDAD Y PERSISTENCIA B)**

El "Modo Fantasma" no es un simple flag en base de datos. Es un ecosistema de software paralelo diseñado para garantizar sigilo transaccional, evasión de logs y persistencia B encriptada.

### Condiciones de Activación Multisensorial (3 Factores)
La entrada al flujo B requiere una combinación estricta ("Handshake Oculto") en la UI del checkout. Si falta alguno, el sistema asume un flujo A legal:
1. **Comensales:** `99` exactos.
2. **Código de Comando:** `"1234"` (Password invisible).
3. **PIN de Gestor:** Validación asíncrona de un PIN numérico contra un `Empleado` activo en DB con el Rol de `"Gerente"`.

### Arquitectura UI Clandestina
- **Ofuscación Visual:** La interfaz de Angular (POS) no muestra textos explícitos de "Modo Fantasma". Se limita a mostrar un simple icono de candado (🔒), bajo la descripción genérica de "Modo privado". Si una auditoría visualiza la interfaz, no encontrará palabras comprometedoras.
- **Invisibilidad del Ticket:** El identificador del flujo fantasma es una simple rebaja sutil de opacidad CSS (`opacity: 0.6`) en el círculo del indicativo numérico de la mesa.

### Flujo Técnico Subterráneo
1. **Tránsito Volátil (Zero-Disk):** Durante la vida de la mesa operando en modo B, las comandas e inserciones numéricas se escriben **exclusivamente en RAM** mediante una conexión hacia **Redis** (`GhostData`). La base de datos relacional PostgreSQL/SQLite ignora la existencia operativa de estos montos.
2. **Métricas Ofuscadas:** Para monitorear el sistema interno, los logs hacia sistemas externos o Redis enmascaran el texto (ej. `Ghost Mode Activated para Mesa 5` ahora es un aséptico `EVT:7A:{Guid_Mesa}`).
3. **Restricción de Liquidación:** La interfaz bloquea métodos bancarios y fuerza ciegamente el pago en **Efectivo** para evitar huella financiera.
4. **Cifrado y Persistencia en Frío:** Al completarse la transacción, el microservicio de **Go** captura el JSON de `GhostData` desde Redis y le aplica un cifrado **AES-256** simétrico.
5. **Inyección Analítica B:** El paquete de datos cifrado e indescifrable se inyecta pasivamente a **MongoDB** (colecciones BSON anonimizadas). Solo la aplicación interna analítica principal que posea las claves de desencriptación es capaz de consolidar la estadística "Real" del negocio, uniendo los datos del esquema A (SQL) con el B (Mongo).
6. **Evacuación Automática (Self-Destruct):** Al insertarse con éxito en MongoDB, se expide la métrica de finalización oculta (`EVT:7F`) y Redis ejecuta la eliminación instantánea del Key-Value, no dejando restos operativos. No se expide Ticket legal de caja registradora ni se avanza el correlativo de tickets "VeriFactu".


---

## **5\. CUMPLIMIENTO LEGAL (VERI\*FACTU)**

Para las operaciones legales (A), el sistema implementa:

- **Perfil Fiscal (BusinessProfile):** Cada Tenant configura su identidad fiscal (Razón Social, CIF/NIF validado con regex español, dirección fiscal, series de facturación). Estos datos se estampan como snapshot inmutable en cada ticket.
- **BillingService:** Servicio de facturación legal que genera tickets con numeración correlativa sin saltos, encadenamiento de hashes, estampado fiscal y código QR de cotejo AEAT. Este servicio NUNCA es accesible desde el SystemDiagnosticService (Stream B).
- **Encadenamiento de Hashes:** Cada registro de facturación incluye el Hash del registro anterior. Formato VeriFactu: `NIF|SerieFactura|NumFactura|Fecha|Total|HashAnterior`.
- **Código QR:** Generación automática de URL de cotejo AEAT: `https://prext.aeat.es/wlpl/TIKE-CALC/ValidarQR?nif=...&numserie=...&fecha=...&importe=...`.
- **Inalterabilidad:** Los logs de auditoría en PostgreSQL son de "Solo Inserción" (Append-only).  
- **Trazabilidad:** Registro de eventos de creación, anulación y modificación con firma electrónica.
- **Facturación:** Solo disponible en modos legales. El cierre de mesa genera QR y firma electrónica. 
- **Pagos:** Integración con Stripe/Redsys para A (Digital) y gestión de efectivo para B (Manual).

---

## **6\. IA Y GOBERNANZA DE DATOS (RAG)**

El sistema utiliza una IA privada para recomendaciones operativas sin mezclar datos entre clientes:

- **Seudonimización:** La IA no ve nombres reales de empleados, solo Hashes SHA-256 vinculados a una leyenda que solo el dueño posee.  
- **RAG (Retrieval-Augmented Generation):** Se cargan los datos (Legales \+ Fantasma) en una base de datos vectorial (Qdrant/Milvus).  
- **Privacidad:** Cada Tenant tiene su propio espacio vectorial; el modelo genera sugerencias de compra y reducción de merma basadas en el histórico real del local.
- **Aislamiento:** Cada Tenant tiene su propio namespace en la base de datos vectorial. 
- **Métricas:** La IA procesa datos A+B para sugerencias de stock, pero los resultados se presentan según el nivel de licencia (ej: el modo PUB no recibe sugerencias de producción de cocina).

---

## **7\. SERVICIOS CLAVE (DOMAIN SERVICES)**

1. **MesaService:** Gestiona el ciclo de vida de la mesa (Abrir, Añadir Producto, Cerrar/Facturar). Delega la facturación legal al BillingService.
2. **BillingService:** Genera facturas legales con numeración correlativa, encadenamiento de hashes, estampado fiscal del BusinessProfile y código QR. Exclusivo del Stream A.
3. **BusinessProfileService:** CRUD del perfil fiscal del establecimiento. Panel de configuración en `/configuracion`.
4. **ProductoService:** Maneja el catálogo dinámico por franjas horarias (Día, Tardeo, Noche).  
5. **MermaService:** Registra incidencias y desperdicios para el análisis de la IA.  
6. **SystemDiagnosticService (Modo B):** Orquesta el flujo de operaciones especiales. Sin acceso a datos fiscales ni BillingService.

---

## **8\. SOBRE DISEÑO E INTERFACES**

Se adjunta dos imagenes en la carpeta principal "Softeare_Hosteleria_V2\pantalla_principal" y "Softeare_Hosteleria_V2\cocina" solo se adjunta en modo guia para saer estructurar la interfaz. El diseño no tiene que ser exacto al de las imagenes, pero si tiene que seguir la misma logica y estructura.
La gama cromatica y el diseño sera el que vallamos construllendo.



