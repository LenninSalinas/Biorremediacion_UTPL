const test = require('node:test');
const assert = require('node:assert/strict');

const esperar = () => new Promise(resolve => setImmediate(resolve));

async function preparar(fallos = {}) {

    const { crearRegistroPartida } = await import(
        '../../public/js/unity/registroPartida.mjs'
    );

    const ventana = new EventTarget();
    const llamadas = [];
    const avisos = [];
    let tick = null;

    ventana.setInterval = (fn) => { tick = fn; return 1; };
    ventana.clearInterval = () => { tick = null; };

    const llamar = (nombre) => async (...args) => {
        llamadas.push([nombre, ...args]);
        if (fallos[nombre]) {
            throw Object.assign(new Error(), { status: fallos[nombre] });
        }
        return { id: 7 };
    };

    const registro = crearRegistroPartida({
        ventana,
        alAvisar: (mensaje) => avisos.push(mensaje),
        api: {
            iniciar: llamar('iniciar'),
            actividad: llamar('actividad'),
            finalizar: llamar('finalizar')
        }
    });

    return {
        registro, llamadas, avisos, fallos,
        minuto: async () => { await tick?.(); },
        emitir: async (tipo) => {
            const evento = new Event(tipo, { cancelable: true });
            ventana.dispatchEvent(evento);
            await esperar();
            return evento;
        }
    };
}

test('Registra inicio, actividad y fin de la practica', async () => {
    const p = await preparar();

    await p.emitir('biorremediacion:inicio');
    await p.minuto();
    await p.emitir('biorremediacion:fin');
    await p.minuto();
    await p.emitir('pagehide');

    assert.deepEqual(p.llamadas, [
        ['iniciar'],
        ['actividad', 7],
        ['finalizar', 7, 'terminada']
    ]);
});

test('Al cerrar la ventana guarda la practica como interrumpida', async () => {
    const p = await preparar();

    assert.equal((await p.emitir('beforeunload')).defaultPrevented, false);

    await p.emitir('biorremediacion:inicio');

    assert.equal((await p.emitir('beforeunload')).defaultPrevented, true);

    await p.emitir('pagehide');

    assert.deepEqual(p.llamadas.at(-1), ['finalizar', 7, 'interrumpida']);
});

test('Reintenta el inicio si fallo el servidor', async () => {
    const p = await preparar({ iniciar: 503 });

    await p.emitir('biorremediacion:inicio');
    assert.match(p.avisos.at(-1), /No se pudo registrar/);

    p.fallos.iniciar = null;
    await p.minuto();

    assert.equal(p.avisos.at(-1), '');
    assert.equal(p.llamadas.length, 2);
});

test('Deja de registrar si la sesion expiro', async () => {
    const p = await preparar({ actividad: 401 });

    await p.emitir('biorremediacion:inicio');
    await p.minuto();
    await p.minuto();

    assert.match(p.avisos.at(-1), /Tu sesión terminó/);
    assert.equal(p.llamadas.length, 2);
});
