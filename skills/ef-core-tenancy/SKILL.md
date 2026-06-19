---
name: ef-core-tenancy
description: "Trigger: EF Core, DbContext, repos, migrations, TenantId, ITenantEntity, HasQueryFilter, IgnoreQueryFilters, raw SQL. Asegura aislamiento por tenant."
license: Apache-2.0
metadata:
  author: "mic"
  version: "1.0"
---

## Activation Contract

Usá este skill al tocar EF Core, `DbContext`, repositorios, migraciones, entidades tenant-owned, filtros globales o SQL manual.

## Hard Rules

- Toda entidad propiedad de un tenant debe exponer `TenantId` e implementar el contrato tenant del proyecto.
- Mantené `HasQueryFilter` activo para entidades tenant-owned; no lo dupliques en cada query como sustituto.
- `IgnoreQueryFilters` requiere justificación, autorización explícita y prueba que demuestre alcance controlado.
- SQL crudo debe filtrar por tenant y parametrizar entradas; nunca interpolar valores.
- No uses filtros o SQL para ocultar transacciones, eludir VeriFactu, borrar auditoría o esconder estado legal.

## Decision Gates

| Situación | Acción |
| --- | --- |
| Nueva entidad tenant-owned | Agregá `TenantId`, contrato y filtro global. |
| Migración toca datos fiscales | Revisá trazabilidad y plan de auditoría. |
| Necesitás `IgnoreQueryFilters` | Documentá motivo y agregá test de aislamiento. |
| Query raw SQL | Parametrizá y exigí predicado de tenant. |

## Execution Steps

1. Clasificá cada entidad: tenant-owned, global o legal/auditable.
2. Verificá modelo, filtros y migración mínima necesaria.
3. Revisá repositorios/queries para evitar escapes cross-tenant.
4. Añadí pruebas de aislamiento y de frontera fiscal cuando aplique.

## Output Contract

Reportá entidades afectadas, filtro tenant aplicado, uso de raw SQL/`IgnoreQueryFilters` y pruebas requeridas.

## References

- `../context.md`
- `../../README.md`
- `../../.agents/rules/buenas-practicas-desarrollo.md`
