import { crear } from '../utils/dom.mjs';

export const ESTADOS = [
    { clave: 'terminadas', clase: 'terminada', nombre: 'Terminadas' },
    { clave: 'interrumpidas', clase: 'interrumpida', nombre: 'Interrumpidas' },
    { clave: 'enCurso', clase: 'en-curso', nombre: 'En curso' }
];

const MESES = [
    'ene', 'feb', 'mar', 'abr', 'may', 'jun',
    'jul', 'ago', 'sep', 'oct', 'nov', 'dic'
];

function etiquetaFecha(fecha, agrupacion) {
    const [anio, mes, dia] = fecha.split('-');
    return agrupacion === 'month'
        ? `${MESES[mes - 1]} ${anio}`
        : `${dia}/${mes}`;
}

function crearMuestra(estado) {
    return crear('span', `muestra ${estado.clase}`);
}

/**
 * «En curso» solo aparece cuando hay alguna práctica en ese estado
 */
export function estadosVisibles(resumen) {
    return ESTADOS.filter(estado =>
        estado.clave !== 'enCurso' || resumen.enCurso > 0);
}

export function dibujarLeyenda(lista, estados) {
    lista.replaceChildren(...estados.map(estado => {
        const item = crear('li');
        item.append(crearMuestra(estado), estado.nombre);
        return item;
    }));
}

/**
 * Límite y divisiones del eje, siempre con números enteros
 */
function calcularEje(maximo) {
    let paso = 1;

    for (let base = 1; ; base *= 10) {
        const opcion = [1, 2, 5].find(n => maximo <= n * base * 4);
        if (opcion) {
            paso = opcion * base;
            break;
        }
    }

    const divisiones = Math.max(1, Math.ceil(maximo / paso));

    return Array.from({ length: divisiones + 1 }, (_, i) => i * paso);
}

/**
 * Tabla con los mismos datos, para lectores de pantalla
 */
function crearTablaOculta(serie, agrupacion, estados) {

    const envoltura = crear('div', 'solo-lector');
    const tabla = crear('table');
    const titulos = tabla.createTHead().insertRow();

    titulos.append(
        crear('th', '', 'Fecha'),
        ...estados.map(estado => crear('th', '', estado.nombre))
    );

    const cuerpo = tabla.createTBody();

    for (const punto of serie) {
        const fila = cuerpo.insertRow();
        fila.append(
            crear('th', '', etiquetaFecha(punto.fecha, agrupacion)),
            ...estados.map(estado =>
                crear('td', '', String(punto[estado.clave])))
        );
    }

    envoltura.append(tabla);

    return envoltura;
}

/**
 * Barras apiladas de prácticas por día, semana o mes
 */
export function dibujarBarras(contenedor, serie, agrupacion, estados) {

    const sumar = (punto) =>
        estados.reduce((total, { clave }) => total + punto[clave], 0);

    const eje = calcularEje(Math.max(...serie.map(sumar), 1));
    const limite = eje.at(-1);

    const grafico = crear('div', 'barras');
    const numeros = crear('div', 'barras-eje');
    const area = crear('div', 'barras-area');
    const fechas = crear('div', 'barras-fechas');
    const globo = crear('div', 'globo');

    grafico.setAttribute('aria-hidden', 'true');
    globo.hidden = true;

    for (const valor of eje) {
        const altura = `${valor / limite * 100}%`;
        const numero = crear('span', '', String(valor));
        const linea = crear('div', 'barras-linea');
        numero.style.bottom = altura;
        linea.style.bottom = altura;
        numeros.append(numero);
        area.append(linea);
    }

    // Con muchas barras o poco ancho, solo se escriben algunas fechas
    const ancho = contenedor.clientWidth || 600;
    const caben = Math.max(1, Math.floor(ancho / 70));
    const salto = Math.ceil(serie.length / caben);

    serie.forEach((punto, indice) => {

        const texto = etiquetaFecha(punto.fecha, agrupacion);
        const columna = crear('div', 'barra-columna');
        const total = sumar(punto);

        if (total) {
            const pila = crear('div', 'barra-pila');
            pila.style.height = `${total / limite * 100}%`;

            for (const estado of estados) {
                if (!punto[estado.clave]) continue;
                const tramo = crear('span', estado.clase);
                tramo.style.flexGrow = punto[estado.clave];
                pila.append(tramo);
            }

            columna.append(pila);
        }

        columna.addEventListener('pointerenter', () => {

            const titulo = agrupacion === 'week'
                ? `Semana del ${texto}`
                : texto;

            globo.replaceChildren(
                crear('strong', '', titulo),
                ...estados.map(estado => {
                    const linea = crear('div');
                    linea.append(
                        crearMuestra(estado),
                        `${estado.nombre}: ${punto[estado.clave]}`
                    );
                    return linea;
                })
            );
            globo.hidden = false;

            // Centrado sobre la barra, sin salirse del gráfico
            const centro = area.offsetLeft + columna.offsetLeft
                + columna.offsetWidth / 2;
            const maximo = grafico.clientWidth - globo.offsetWidth;

            globo.style.left = `${Math.max(0,
                Math.min(centro - globo.offsetWidth / 2, maximo))}px`;
        });

        area.append(columna);
        fechas.append(crear('span', '', indice % salto ? '' : texto));
    });

    area.addEventListener('pointerleave', () => {
        globo.hidden = true;
    });

    grafico.append(numeros, area, fechas, globo);
    contenedor.replaceChildren(
        grafico,
        crearTablaOculta(serie, agrupacion, estados)
    );
}

/**
 * Anillo con la proporción de cada estado
 */
export function dibujarAnillo(contenedor, resumen, estados) {

    const SVG = 'http://www.w3.org/2000/svg';
    const total = resumen.practicas;

    const anillo = crear('div', 'anillo');
    const dibujo = crear('div', 'anillo-dibujo');
    const svg = document.createElementNS(SVG, 'svg');
    const centro = crear('p');
    const leyenda = crear('ul', 'leyenda');

    svg.setAttribute('viewBox', '0 0 36 36');
    svg.setAttribute('aria-hidden', 'true');

    function agregarArco(color, inicio, largo) {
        const arco = document.createElementNS(SVG, 'circle');
        arco.setAttribute('cx', '18');
        arco.setAttribute('cy', '18');
        arco.setAttribute('r', '15.5');
        arco.setAttribute('pathLength', '100');
        arco.setAttribute('stroke-dasharray', `${largo} ${100 - largo}`);
        arco.setAttribute('stroke-dashoffset', String(-inicio));
        arco.style.stroke = color;
        svg.append(arco);
    }

    const presentes = estados.filter(({ clave }) => resumen[clave] > 0);

    // Espacio blanco entre tramos, solo si hay más de uno
    const espacio = presentes.length > 1 ? 1.2 : 0;
    let inicio = 0;

    if (!total) agregarArco('#dbe7ee', 0, 100);

    for (const { clave, clase } of presentes) {
        const parte = resumen[clave] / total * 100;
        agregarArco(
            `var(--${clase})`,
            inicio,
            Math.max(parte - espacio, 0.5)
        );
        inicio += parte;
    }

    centro.append(crear('strong', '', String(total)), 'en total');
    dibujo.append(svg, centro);

    for (const estado of estados) {
        const cantidad = resumen[estado.clave];
        const porcentaje = total ? Math.round(cantidad / total * 100) : 0;
        const item = crear('li');
        item.append(
            crearMuestra(estado),
            estado.nombre,
            crear('strong', '', `${cantidad} (${porcentaje}%)`)
        );
        leyenda.append(item);
    }

    anillo.append(dibujo, leyenda);
    contenedor.replaceChildren(anillo);
}
