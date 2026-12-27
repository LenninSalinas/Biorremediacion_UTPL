// Debe coincidir con la animación limpiar-agua de paisaje.css
const DURACION_MS = 2600;

const btnIngresar = document.getElementById('btnIngresar');

const sinAnimaciones = window.matchMedia('(prefers-reduced-motion: reduce)');

// El botón es un enlace normal al login: aquí solo se añade la transición
btnIngresar.addEventListener('click', (evento) => {

    const abreOtraPestana =
        evento.ctrlKey || evento.metaKey || evento.shiftKey;

    if (abreOtraPestana || sinAnimaciones.matches) return;

    evento.preventDefault();

    // Evita repetir la transición con varios clics
    if (document.body.classList.contains('ingresando')) return;

    window.scrollTo({ top: 0 });
    document.body.classList.add('ingresando');

    setTimeout(() => {
        window.location.assign(btnIngresar.href);
    }, DURACION_MS);
});

// Al volver con el botón Atrás, el navegador puede restaurar la página
// ya desvanecida: se deja como al principio
window.addEventListener('pageshow', () => {
    document.body.classList.remove('ingresando');
});
