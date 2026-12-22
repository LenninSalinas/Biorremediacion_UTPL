# Valores de referencia de las sondas

> Simulador de Biorremediación — Actividad 5 de la planificación del Prácticum 2.1
> Valores de pH, oxígeno disuelto (OD) y conductividad eléctrica (CE) de los cinco puntos de muestreo, con la fuente que respalda cada uno.
> Fecha: 17 de diciembre de 2026.
> El tipo de cuerpo de agua que representa cada punto ya se validó en el Prácticum anterior. Este documento respalda los valores de cada parámetro.

## Resumen

| Punto | Objeto en la escena | pH | OD (mg/L) | CE (µS/cm) | Estado del respaldo |
|---|---|---|---|---|---|
| 1. Lago | `Lugar1_Lago` | 7,5 ± 0,2 | 7,5 ± 0,3 | 250 ± 20 | Respaldado |
| 2. Aguas residuales domésticas | `Lugar2_Aguas_Resi_Domes` | 7,2 ± 0,3 | 1,0 ± 0,5 | 950 ± 80 | Respaldado |
| 3. Reserva natural | `Lugar3_Reserva` | 7,0 ± 0,2 | 8,0 ± 0,3 | 80 ± 10 | Respaldado |
| 4. Agricultura y ganadería | `Lugar4_Agricultura_Ganadería` | 7,8 ± 0,2 | 4,5 ± 0,5 | 600 ± 50 | Respaldado |
| 5. Minería | `Lugar5_Mineria` | 3,0 ± 0,2 | 2,8 ± 0,4 | 2200 ± 150 | pH respaldado; OD y CE con respaldo parcial |

- **Valor**: lectura central que debe mostrar el multiparámetro en ese punto.
- **Margen (±)**: variación máxima de cada lectura respecto al valor central. Cada parámetro tiene su propio margen.
- Unidades: pH sin unidades; OD en mg/L; CE en µS/cm a 25 °C (1 mmho/cm = 1 dS/m = 1000 µS/cm).
- El escenario está a unos **2060 m s. n. m.**, que es la altitud base del GPS simulado (`GPS_IN_GAME.altitudBase`).

---

## 1. Marco normativo (Ecuador)

La referencia principal es el **Anexo 1 del Libro VI del TULSMA**, expedido por el Acuerdo Ministerial 097-A [1]. Estos son los criterios que se usan en este documento:

| Tabla del Anexo 1 | Uso del agua | pH | Oxígeno disuelto | Conductividad / sólidos |
|---|---|---|---|---|
| Tabla 1 | Fuentes para consumo humano y doméstico | 6–9 | — | — |
| Tabla 2 | Preservación de la vida acuática (agua dulce) | 6,5–9 | > 80 % de saturación | — |
| Tabla 3 | Riego agrícola | 6–9 | 3 mg/L | — |
| Tabla 4 | Niveles de calidad para riego | Rango normal 6,5–8,4 | — | CE sin restricción < 0,7 mmhos/cm (700 µS/cm); ligera a moderada 0,7–3,0; severa > 3,0 |
| Tabla 5 | Uso pecuario | — | — | Sólidos disueltos totales ≤ 3000 mg/L |
| Tabla 9 | Límite de descarga a un cuerpo de agua dulce | 6–9 | — | — |

### Saturación de oxígeno a la altitud del escenario

La Tabla 2 expresa el oxígeno disuelto como **porcentaje de saturación**. Por eso hace falta saber cuánto oxígeno puede contener el agua en el escenario.

- La saturación a nivel del mar es de **10,07 mg/L a 15 °C** y de **10,76 mg/L a 12 °C** (EPA, Tabla 5.3 [5]).
- El agua contiene menos oxígeno a mayor altitud [5].
- **Estimación propia (no tomada de las fuentes):** a 2060 m la presión atmosférica es de aproximadamente 0,78 atm, según la fórmula barométrica con una altura de escala de 8,4 km. Con esa corrección, la saturación queda cerca de **7,9 mg/L a 15 °C** y **8,4 mg/L a 12 °C**.
- Según esa estimación, para cumplir el criterio de > 80 % de saturación hacen falta unos **6,3 mg/L o más** a 15 °C.

---

## 2. Valores por punto de muestreo

### Punto 1 — Lago (`Lugar1_Lago`)

Cuerpo de agua dulce en buen estado, apto para la vida acuática.

| Parámetro | Valor anterior en la escena | Valor aplicado | Respaldo |
|---|---|---|---|
| pH | 7,5 | 7,5 ± 0,2 | Dentro del criterio de la Tabla 2 (6,5–9) [1]. |
| OD | 8,2 | **7,5 ± 0,3** | Equivale a unos 95 % de saturación a 15 °C y 2060 m (estimación de la sección 1). Cumple el criterio de > 80 % de la Tabla 2 [1]. Con 8,2 mg/L, el lago quedaría sobresaturado a esa altitud. |
| CE | 250 | 250 ± 20 | Dentro del rango de 150–500 µS/cm propio de ríos con buenas poblaciones de peces [4]. |

### Punto 2 — Aguas residuales domésticas (`Lugar2_Aguas_Resi_Domes`)

Descarga de aguas servidas sin tratar, con mucha materia orgánica.

| Parámetro | Valor anterior en la escena | Valor aplicado | Respaldo |
|---|---|---|---|
| pH | 6,8 | **7,2 ± 0,3** | La FAO registra aguas residuales municipales con pH de 7,1 y 7,8 (Tabla 3 [2]). El agua residual doméstica suele ser casi neutra. |
| OD | 1,5 | **1,0 ± 0,5** | Las bacterias consumen el oxígeno al descomponer la materia orgánica de las aguas residuales [5]. |
| CE | 950 | 950 ± 80 | Los sólidos disueltos del agua residual doméstica son de 250 mg/L (débil), 500 mg/L (media) y 850 mg/L (fuerte) (Tabla 1 [2]). Con la equivalencia de la FAO (mg/L ≈ 640 × CE en dS/m) [2], eso corresponde a unos 390, 780 y 1330 µS/cm. Una fosa séptica en mal estado eleva la conductividad [4]. |

### Punto 3 — Reserva natural (`Lugar3_Reserva`)

Quebrada de cabecera protegida, sin actividades humanas. Es el punto de comparación con agua limpia. En la planificación figuraba como el «quinto punto sin describir».

| Parámetro | Valor anterior en la escena | Valor aplicado | Respaldo |
|---|---|---|---|
| pH | 7,2 | **7,0 ± 0,2** | Dentro de los criterios de las Tablas 1 y 2 [1]. |
| OD | 9,0 | **8,0 ± 0,3** | El agua fría contiene más oxígeno [5], pero a 2060 m la saturación ronda los 8,4 mg/L a 12 °C (sección 1). Con 9,0 mg/L la quebrada estaría sobresaturada, salvo que el agua estuviera a unos 8 °C. Con 8,0 mg/L queda cerca del 95 % de saturación. |
| CE | 80 | 80 ± 10 | Las aguas que corren sobre roca poco soluble tienen conductividad baja [4]. Los ríos tienen en general entre 50 y 1500 µS/cm [4]. 80 µS/cm representa una quebrada poco mineralizada y sin contaminación. |

### Punto 4 — Agricultura y ganadería (`Lugar4_Agricultura_Ganadería`)

Canal o quebrada que recibe la escorrentía de cultivos y pastizales con ganado.

| Parámetro | Valor anterior en la escena | Valor aplicado | Respaldo |
|---|---|---|---|
| pH | 7,8 | 7,8 ± 0,2 | Dentro del rango normal del agua de riego, 6,5–8,4 (Tabla 4 [1]). |
| OD | 4,5 | 4,5 ± 0,5 | La escorrentía de granjas y de corrales de engorde aporta materia orgánica que consume oxígeno [5]. Hay casos documentados en los que el oxígeno disuelto bajó por debajo de las normas por la escorrentía de estiércol [6]. 4,5 mg/L no llega al 80 % de saturación de la Tabla 2 [1], pero supera los 3 mg/L de la Tabla 3 para riego [1]. |
| CE | 600 | 600 ± 50 | El pastoreo aumentó entre un 6 % y un 78 % los sólidos disueltos y los nutrientes de la escorrentía [6]. Los nitratos y fosfatos elevan la conductividad [4]. 600 µS/cm supera el rango de 150–500 µS/cm de los ríos con buena pesca [4], pero sigue por debajo de 700 µS/cm, sin restricción para riego (Tabla 4 [1]). |

### Punto 5 — Minería (`Lugar5_Mineria`)

Drenaje ácido de mina: agua que pasó por roca con sulfuros, con metales disueltos. En el sur de Ecuador es el caso de la zona minera de Zaruma–Portovelo.

| Parámetro | Valor anterior en la escena | Valor aplicado | Respaldo |
|---|---|---|---|
| pH | 3,5 | **3,0 ± 0,2** | Un pH menor que 3 indica agua fuertemente ácida, y entre 3 y 5 agua que genera acidez [3]. Los casos documentados por la EPA tienen pH de 2,37 a 3,21 en la descarga de un depósito de roca de mina y de 2,5 a 3,3 en el agua de la mina Berkeley Pit [3]. Con pH 3,0 el punto incumple claramente las Tablas 2 y 9 (pH 6–9) [1]. |
| OD | 2,8 | 2,8 ± 0,4 | **Respaldo parcial.** No se encontró una medición publicada de oxígeno disuelto en drenaje ácido de mina. Se mantiene el valor anterior, pendiente de una fuente. |
| CE | 2200 | 2200 ± 150 | **Respaldo parcial.** El drenaje ácido de mina contiene mucho sulfato y metales disueltos (cobre, hierro, manganeso, zinc, entre otros) [3], iones que elevan la conductividad [4]. Las aguas industriales llegan hasta 10 000 µS/cm [4]. No se encontró una medición publicada de drenaje ácido de mina con la que comparar el valor exacto. |

---

## 3. Cambios aplicados en el simulador

Estos cambios corresponden a la **actividad 6** (corrección de las lecturas de las sondas).

1. **Margen propio para cada parámetro.** Antes, `WaterZone` aplicaba el mismo `variationRange` a los tres parámetros: con 0,1, la conductividad variaba ±0,1 µS/cm, una diferencia que no se ve. Ahora tiene tres campos, `phVariation`, `dissolvedOxygenVariation` y `conductivityVariation`. El antiguo `rangoVariacion`/`variationRange` pasa a `phVariation` mediante `[FormerlySerializedAs]`.
2. **Valores aplicados** en las cinco instancias de `SampleScene`, con los valores y márgenes de la tabla del resumen. Los cambios respecto a los anteriores son los que figuran en negrita en las tablas de la sección 2. Los overrides de la escena usan ya los nombres actuales de los campos (`basePh`, `baseDissolvedOxygen`, `baseConductivity`).
3. **Prefabs de `Prefabs Available/Lugar*`:** los campos se renombraron a los nombres actuales y se añadieron los márgenes de OD (0,3) y CE (20) como valores por defecto. Los valores reales de cada punto están en la escena.

### Pendiente en el simulador

1. **Prefabs sin uso.** La escena usa los prefabs de `Prefabs Available/` con sus valores modificados en la propia escena. Los prefabs de `Prefabs Lugares Muestreo/` tienen otros valores y otros nombres (`Lugar3_Agricultura_Intensiva`, `Lugar4_Pozo`) y ninguna escena los usa. Además, la instancia `Lugar4_Agricultura_Ganadería` proviene del prefab `Lugar4_Pozo`. Conviene unificarlo para que no haya dos fuentes de valores.

## 4. Pendientes

- Encontrar una fuente con mediciones de oxígeno disuelto y conductividad en drenaje ácido de mina, de preferencia de Zaruma–Portovelo, para el punto 5.
- Si se dispone de mediciones de campo de la UTPL, sustituir los valores generales por datos locales.

---

## Fuentes

1. Ministerio del Ambiente del Ecuador. (2015). *Acuerdo Ministerial No. 097-A. Anexo 1 del Libro VI del Texto Unificado de Legislación Secundaria del Ministerio del Ambiente: Norma de calidad ambiental y de descarga de efluentes: recurso agua* (Tablas 1, 2, 3, 4, 5 y 9). Registro Oficial, Edición Especial N.º 387, 4 de noviembre de 2015. <https://faolex.fao.org/docs/pdf/ecu155128.pdf>
2. Pescod, M. B. (1992). *Wastewater treatment and use in agriculture* (FAO Irrigation and Drainage Paper 47), cap. 1 «Wastewater characteristics and effluent quality parameters», Tablas 1 y 3. FAO. <https://www.fao.org/4/t0551e/t0551e03.htm>
3. U.S. Environmental Protection Agency. (1994). *Acid mine drainage prediction* (EPA530-R-94-036). Office of Solid Waste. <https://www.epa.gov/sites/default/files/2015-09/documents/amd.pdf>
4. U.S. Environmental Protection Agency. (2012). *5.9 Conductivity*. Volunteer Stream Monitoring: A Methods Manual (archivo). <https://archive.epa.gov/water/archive/web/html/vms59.html>
5. U.S. Environmental Protection Agency. (2012). *5.2 Dissolved oxygen and biochemical oxygen demand* (Tabla 5.3). Volunteer Stream Monitoring: A Methods Manual (archivo). <https://archive.epa.gov/water/archive/web/html/vms52.html>
6. Alberta Agriculture and Rural Development. (2002, revisado en 2018). *A primer on water quality: Impact of livestock production practices on water quality*. <https://www1.agric.gov.ab.ca/$department/deptdocs.nsf/all/wat3349>
