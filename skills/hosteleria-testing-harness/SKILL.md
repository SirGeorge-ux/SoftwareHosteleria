---
name: hosteleria-testing-harness
description: "Trigger: tests, dotnet test, WebApplicationFactory, SQLite in-memory, integration tests, Angular tests, Go edge tests. Exige cobertura de comportamiento."
license: Apache-2.0
metadata:
  author: "mic"
  version: "1.0"
---

## Activation Contract

Usá este skill al crear, ajustar o ejecutar pruebas .NET, Angular o Go, especialmente integración con `WebApplicationFactory` y SQLite en memoria.

## Hard Rules

- Probá comportamiento observable, no detalles internos frágiles.
- Usá comandos enfocados; no ejecutes suites amplias si el cambio pide una frontera concreta.
- En integración .NET, usá SQLite `:memory:` y mantené la conexión viva por test harness.
- No generes `.db` persistidos ni fixtures que oculten estado fiscalmente relevante.
- Cubrí límites tenant/fiscal/stream cuando el cambio toque billing, VeriFactu, checkout o mesas.

## Decision Gates

| Situación | Acción |
| --- | --- |
| Caso HTTP/API | Preferí `WebApplicationFactory` con datos mínimos. |
| Consulta EF Core | Probá contra SQLite `:memory:`, no mocks de LINQ. |
| UI Angular | Verificá eventos, inputs/outputs y render observable. |
| Edge Go | Aislá la unidad y fijá casos límite explícitos. |

## Execution Steps

1. Nombrá el comportamiento y la frontera legal/tenant relevante.
2. Prepará datos mínimos, deterministas y no persistidos.
3. Ejecutá solo el comando enfocado acordado para esa frontera.
4. Reportá cobertura, comando usado y cualquier hueco fiscal o tenancy.

## Output Contract

Devolvé escenario probado, comando enfocado, resultado y cobertura de tenant/fiscal/stream.

## References

- `../context.md`
- `../../README.md`
- `../../.agents/rules/buenas-practicas-desarrollo.md`
