---
name: angular-dumb-ui
description: "Trigger: Angular, components, templates, routes, Signals, Tailwind, POS, checkout, table flows. Mantiene UI presentacional y honesta."
license: Apache-2.0
metadata:
  author: "mic"
  version: "1.0"
---

## Activation Contract

Usá este skill al tocar Angular, componentes, templates, rutas, Signals, Tailwind o flujos POS/checkout/mesas.

## Hard Rules

- Componentes presentacionales reciben datos y emiten eventos; no deciden reglas de negocio, tenant, billing o fiscalidad.
- Las decisiones legales y de flujo salen de API/Application; la UI solo representa estado autorizado.
- No implementes enforcement solo en UI: toda restricción crítica debe existir en backend.
- No ocultes ni maquilles estado legal/fiscal; etiquetas, badges y acciones deben ser honestas y auditables.
- Signals y estado local son para interacción visual, no para fuente de verdad fiscal.

## Decision Gates

| Situación | Acción |
| --- | --- |
| Componente calcula regla fiscal | Mové decisión a Application/API. |
| Acción POS/checkout/mesa | Emití evento y esperá resultado del backend. |
| Estado complejo compartido | Confirmá ownership antes de crear store/Signal global. |
| Copy legal o fiscal | Usá texto claro, no ambiguo ni tranquilizador falso. |

## Execution Steps

1. Separá container/ruta de componente dumb antes de escribir UI.
2. Definí inputs, outputs y estados visibles desde contratos API.
3. Renderizá loading/error/empty/success sin inventar estado legal.
4. Añadí pruebas de interacción cuando cambie un flujo crítico.

## Output Contract

Reportá componentes tocados, fuente de decisión, eventos emitidos y protección backend esperada.

## References

- `../context.md`
- `../../README.md`
- `../../.agents/rules/buenas-practicas-desarrollo.md`
