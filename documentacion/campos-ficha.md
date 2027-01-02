# Campos de la ficha de registro

Lista de los campos de la ficha «Registro de toma de muestra» (R.7.3.2, versión 6) que el estudiante completa en el simulador. Sirve para dos cosas:

- **En el juego (actividad 9):** saber qué se rellena solo, qué escribe el estudiante y qué se valida.
- **En la web:** reconstruir la hoja para que los docentes vean lo que hizo cada estudiante.

> **Estado: propuesta.** Hoy la ficha existe en el juego, pero no se rellena sola, no se valida y no se guarda. Los nombres de la columna «Clave» y las reglas se pueden cambiar hasta que los dos los aprueben.

Hay **una ficha por punto de muestreo**, así que una partida completa tiene 5. En cada punto se toman **2 muestras de agua**, y sus dos códigos van en la misma ficha.

## Campos

«Nombre en Unity» es el `name` del campo en `RegistroMuestra.uxml`.

### Datos generales

| Campo en la hoja | Clave | Nombre en Unity | Quién lo llena | Obligatorio | Valor válido |
|---|---|---|---|---|---|
| Proyecto/Cliente | `proyecto` | `proyecto-field` | Estudiante | Sí | Texto, hasta 100 caracteres |
| Nombre del responsable | `responsable` | `responsable-field` | Estudiante | Sí | Texto, hasta 100 caracteres |

### A. Punto donde se toma la muestra

| Campo en la hoja | Clave | Nombre en Unity | Quién lo llena | Obligatorio | Valor válido |
|---|---|---|---|---|---|
| Lugar | `lugar` | `lugar-field` | Estudiante | Sí | Texto, hasta 100 caracteres |
| Sitio | `sitio` | `sitio-field` | Automático | Sí | Nombre del punto de muestreo |
| Fecha | `fecha` | `fecha-field` | Automático | Sí | `AAAA-MM-DD` |
| Hora | `hora` | `hora-field` | Automático | Sí | `HH:mm`, de 00:00 a 23:59 |
| Altitud (msnm) | `altitud_msnm` | `altitud-field` | Automático (GPS) | Sí | Número, 1 decimal |
| Latitud | `latitud` | `latitud-field` | Automático (GPS) | Sí | Grados decimales, 5 decimales |
| Longitud | `longitud` | `longitud-field` | Automático (GPS) | Sí | Grados decimales, 5 decimales |
| Croquis | — | `croquis-drawing-area` | Nadie | No | En el juego es un recuadro vacío: no se guarda |

### B. Muestra

| Campo en la hoja | Clave | Nombre en Unity | Quién lo llena | Obligatorio | Valor válido |
|---|---|---|---|---|---|
| Código, físico químico (2 casillas) | `codigos.fisico_quimico` | `codigo-fq-1-field`, `codigo-fq-2-field` | Automático, con el código de la etiqueta de cada botella | Sí, los dos | Como `LAG-01` y `LAG-02` |
| Código, metales pesados (2 casillas) | `codigos.metales_pesados` | `codigo-mp-1-field`, `codigo-mp-2-field` | Estudiante | No | Texto, hasta 20 caracteres |
| Código, microbiológicos (2 casillas) | `codigos.microbiologicos` | `codigo-mb-1-field`, `codigo-mb-2-field` | Estudiante | No | Texto, hasta 20 caracteres |
| Matriz | `matriz` | `matriz-agua-natural-toggle`, `matriz-agua-consumo-toggle`, `matriz-agua-residual-toggle`, `matriz-otros-toggle` | Estudiante | Sí, solo una | `natural`, `consumo`, `residual` u `otros` |
| Especifique | `matriz_especifique` | `matriz-especifique-field` | Estudiante | Solo si la matriz es `otros` | Texto, hasta 100 caracteres |
| Tipo de muestra | `tipo_muestra` | `tipo-simple-toggle`, `tipo-compuesta-toggle` | Estudiante | Sí, solo uno | `simple` o `compuesta` |

### C. Parámetros medidos en el sitio

Cada parámetro se mide **2 veces**. Se guardan las dos lecturas y su promedio.

| Campo en la hoja | Clave | Nombre en Unity | Quién lo llena | Obligatorio | Valor válido |
|---|---|---|---|---|---|
| pH | `parametros.ph` | `param-ph-field` | Automático (sonda) | Sí | De 0 a 14, 2 decimales |
| Oxígeno disuelto (mg/l) | `parametros.oxigeno_disuelto_mg_l` | `param-oxigeno-disuelto-field` | Automático (sonda) | Sí | 0 o más, 2 decimales |
| Conductividad eléctrica (uS/cm) | `parametros.conductividad_us_cm` | `param-conductividad-field` | Automático (sonda) | Sí | 0 o más, sin decimales |
| Temperatura del agua (°C) | `parametros.temperatura_agua_c` | `param-temp-agua-field` | Nadie | No | `null` |
| Saturación OD (%) | `parametros.saturacion_od_pct` | `param-saturacion-od-field` | Nadie | No | `null` |
| Turbiedad (NTU) | `parametros.turbiedad_ntu` | `param-turbiedad-field` | Nadie | No | `null` |

Los tres últimos no se miden. En el archivo van como `null` y en la hoja se muestran como **«No disponible en el simulador»**.

### D. Condiciones climáticas y E. Observaciones

| Campo en la hoja | Clave | Nombre en Unity | Quién lo llena | Obligatorio | Valor válido |
|---|---|---|---|---|---|
| Temperatura ambiente (°C) | `clima.temperatura_ambiente_c` | `clima-temp-ambiente-field` | Por decidir | No | Número o `null` |
| Humedad relativa (%) | `clima.humedad_relativa_pct` | `clima-humedad-field` | Por decidir | No | De 0 a 100 o `null` |
| Clima | `clima.estado` | `clima-clima-field` | Estudiante | No | Texto, hasta 50 caracteres |
| Observaciones | `observaciones` | `observaciones-field` | Estudiante | No | Texto, hasta 500 caracteres |

El encabezado y el «Control de cambios» de la hoja son texto fijo: la web los puede escribir directamente, sin recibirlos del juego.

## Formato para la web

La base de datos ya tiene dónde guardarlo: la columna `actividad_realizada` (JSONB) de la tabla `sesiones_simulador`. Se propone guardar la partida completa así (el ejemplo muestra un solo punto, con datos inventados):

```json
{
  "version_formato": 1,
  "inicio": "2026-12-31T10:20:00-05:00",
  "fin": "2026-12-31T10:58:00-05:00",
  "terminada": true,
  "muestras": [
    {
      "punto": { "numero": 1, "nombre": "Lago" },
      "proyecto": "Práctica de biorremediación",
      "responsable": "Nombre del estudiante",
      "lugar": "Loja",
      "sitio": "Lago",
      "fecha": "2026-12-31",
      "hora": "10:49",
      "altitud_msnm": 2092.0,
      "latitud": -4.00069,
      "longitud": -79.20112,
      "codigos": {
        "fisico_quimico": ["LAG-01", "LAG-02"],
        "metales_pesados": ["", ""],
        "microbiologicos": ["", ""]
      },
      "matriz": "natural",
      "matriz_especifique": "",
      "tipo_muestra": "simple",
      "parametros": {
        "ph": { "lecturas": [7.46, 7.56], "promedio": 7.51 },
        "oxigeno_disuelto_mg_l": { "lecturas": [7.40, 7.60], "promedio": 7.50 },
        "conductividad_us_cm": { "lecturas": [244, 258], "promedio": 251 },
        "temperatura_agua_c": null,
        "saturacion_od_pct": null,
        "turbiedad_ntu": null
      },
      "clima": {
        "temperatura_ambiente_c": null,
        "humedad_relativa_pct": null,
        "estado": "Soleado"
      },
      "observaciones": ""
    }
  ]
}
```

- **Quién es el estudiante no va en el archivo.** La web lo sabe por la sesión iniciada (`id_usuario`), y así nadie puede enviar una hoja a nombre de otro.
- **`punto.numero` va de 1 a 5** y no cambia aunque se corrija el nombre que se ve en el juego: 1 Lago, 2 Aguas residuales domésticas, 3 Reserva natural, 4 Agricultura y ganadería, 5 Minería.
- **`terminada`** es `true` cuando el estudiante pulsa «Terminar».

## Quién hace cada parte

| Parte | Responsable |
|---|---|
| La ficha dentro del juego: rellenarla, validarla y guardarla | Lennin Salinas |
| Enviar la ficha desde el juego con el formato de este documento | Lennin Salinas |
| Recibirla, guardarla en la base de datos y mostrar la hoja a los docentes | Jefferson Sánchez |
| Poner el juego dentro de la página web | Jefferson Sánchez |

## Por decidir

1. **¿El promedio o las dos lecturas?** La hoja oficial tiene una sola casilla por parámetro. Propuesta: mostrar el promedio en la hoja y las dos lecturas aparte. Falta la respuesta de los clientes.
2. **Coordenadas.** La hoja dice «Latitud (UTM)» y «Longitud (UTM)», pero el GPS del juego da grados decimales. Hay que elegir: convertir a UTM o dejar grados e indicarlo.
3. **Temperatura ambiente y humedad.** El juego no tiene con qué medirlas. Propuesta: tratarlas igual que la turbiedad, «No disponible en el simulador».
4. **Cómo llega la hoja a la web.** Hoy el juego se abre en itch.io, en otra página, y desde ahí no se sabe qué estudiante inició sesión. Para guardar la hoja, el juego tiene que estar dentro de `simulador.html`, y la web necesita una dirección que la reciba.
