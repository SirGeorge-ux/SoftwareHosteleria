---
name: hosteleria-resilience
description: "Trigger: SystemDiagnostic, DiagnosticCache, MetricSync, SpecialContext, Sincronizar Terminal, IConfiguration, retry, fallback, timeout, circuit breaker. Exige resiliencia y tolerancia a datos."
license: Apache-2.0
metadata:
  author: "mic"
  version: "1.0"
---

## Activation Contract

Active este skill al modificar o crear cualquier código que interactúe con dependencias externas (Redis, MongoDB, servicio Go de cifrado), al trabajar sobre `SystemDiagnosticService` o `DiagnosticCache`, al configurar cadenas de conexión, o al implementar políticas de reintento, timeout, fallback o circuit breaker.

## Hard Rules

1. Nunca incruste cadenas de conexión en código. Use `IConfiguration` con sobreescritura por variable de entorno para Redis, MongoDB y cualquier dependencia externa.
2. Nunca inicialice conexiones críticas de forma síncrona en constructores. Use inicialización diferida (`Lazy<T>`) o `IConnectionMultiplexer` con reconexión automática.
3. Envuelva toda llamada HTTP externa con Polly: reintento con backoff exponencial + timeout + circuit breaker. Lance excepciones de dominio específicas (`EncryptionServiceUnavailableException`), nunca `Exception` genérica.
4. Implemente siempre un dead-letter queue o buffer local para métricas de diagnóstico. Las métricas deben sobrevivir a caídas de Redis o MongoDB.
5. Las fallas en Stream A (fiscal/VeriFactu) deben ser explícitas y bloqueantes. Stream B (diagnóstico) puede degradarse silenciosamente, pero nunca debe corromper datos del Stream A.
6. Valide los valores de disparo de `DiagnosticSettings` (`TriggerComensales`, `TriggerCode`) al iniciar la aplicación. Rechace ceros o vacíos.
7. Agregue healthchecks de Docker para Redis y MongoDB en `docker-compose.yml`.
8. Todo camino resiliente debe incluir una prueba que demuestre el comportamiento de fallback o reintento.

## Decision Gates

| Situación | Acción |
| --- | --- |
| Nueva dependencia externa | Envolver con Polly + timeout + tipos de excepción específicos |
| Interacción con Redis/MongoDB | Garantizar inicialización diferida, reconexión automática y dead-letter queue para escrituras |
| Llamada al servicio Go de cifrado | Reintento con backoff, circuit breaker, fallback o encolado ante fallo |
| Cambio de configuración | Usar `IConfiguration`, nunca hardcodear; validar al iniciar |
| Operación de Stream B | Degradar con gracia; nunca bloquear ni corromper Stream A |
| Operación de Stream A | Fallar con visibilidad; nunca tragar errores fiscales en silencio |

## Execution Steps

1. Identifique la dependencia afectada (Redis, MongoDB, Go encryption, configuración) y el stream correspondiente (A o B).
2. Envuelva la llamada externa con políticas Polly adecuadas (retry con backoff, timeout, circuit breaker) y defina excepciones de dominio específicas.
3. Para escrituras de diagnóstico (Stream B), implemente dead-letter queue o buffer local que garantice la no pérdida de métricas sin tocar datos fiscales.
4. Agregue healthchecks Docker donde falten y valide `DiagnosticSettings` al arranque de la aplicación.
5. Escriba pruebas que demuestren cada camino resiliente: fallback, reintento, aislamiento Stream A/B y supervivencia de métricas ante caída de infraestructura.

## Output Contract

Reporte:
- Dependencias externas identificadas y políticas Polly aplicadas.
- Dead-letter queue o buffer local implementado (si aplica a Stream B).
- Validación de configuración y healthchecks Docker agregados.
- Pruebas de resiliencia escritas y su resultado.
- Riesgo de corrupción entre streams evaluado y descartado.

## References

- `../context.md`
- `../../README.md`
- `../../.agents/rules/buenas-practicas-desarrollo.md`
