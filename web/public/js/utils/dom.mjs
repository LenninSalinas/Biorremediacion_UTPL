/**
 * Crea un elemento. El texto nunca se interpreta como HTML
 */
export function crear(etiqueta, clase = '', texto = '') {
    const elemento = document.createElement(etiqueta);
    if (clase) elemento.className = clase;
    if (texto !== '') elemento.textContent = texto;
    return elemento;
}
