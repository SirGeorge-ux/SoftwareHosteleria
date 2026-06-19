---
name: hosteleria-architecture
description: "Trigger: architecture, C# backend, controllers, domain/application services, licensing, VeriFactu, Stream A/B. Protege límites backend y cumplimiento fiscal."
license: Apache-2.0
metadata:
  author: "mic"
  version: "1.0"
---

## Activation Contract

Usá este skill al tocar arquitectura backend C#, controllers, servicios de dominio/aplicación, licenciamiento, VeriFactu o límites Stream A/B.

## Hard Rules

- Mantené dirección hexagonal: UI/API → Application → Domain; infraestructura depende hacia adentro.
- Controllers finos: validar entrada, invocar casos de uso y mapear respuestas; no reglas fiscales ni de negocio ahí.
- Todo flujo legal/fiscal debe ser auditable: no ocultes transacciones, no saltees VeriFactu, no borres ni evadas logs.
- Respetá límites de tenant, billing y Stream A/B; no cruces datos sin autorización explícita.
- Cualquier cambio en fiscalidad, licencias o streams exige pruebas de frontera.

## Decision Gates

| Situación | Acción |
| --- | --- |
| Regla de negocio en controller | Movela a Application/Domain. |
| Integración externa o persistencia | Encapsulala en puerto/adaptador. |
| Impacta VeriFactu/licencia/billing | Exigí flujo auditable y prueba dedicada. |
| Cruza Stream A/B | Validá contrato y ownership antes de escribir. |

## Execution Steps

1. Identificá capa afectada y dirección de dependencia.
2. Ubicá reglas en Domain/Application; dejá adaptadores en Infrastructure.
3. Verificá que tenant, billing y fiscalidad se preserven de extremo a extremo.
4. Añadí o pedí pruebas enfocadas para límites legales, tenant y streams.

## Output Contract

Reportá capa tocada, límites preservados, riesgos fiscales revisados y pruebas necesarias o ejecutadas.

## References

- `../context.md`
- `../../README.md`
- `../../.agents/rules/buenas-practicas-desarrollo.md`
