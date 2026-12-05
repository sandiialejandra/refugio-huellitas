// Utilidades compartidas: llamar a la API desde la interfaz y mostrar
// la solicitud, la respuesta del servicio y los errores de validación.

/** Envía un POST con JSON y devuelve { ok, status, datos, ms, solicitud }. */
async function llamarApi(url, cuerpo) {
    const inicio = performance.now();
    let resp;
    try {
        resp = await fetch(url, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(cuerpo)
        });
    } catch (e) {
        return { ok: false, status: 0, datos: { title: 'Sin conexión con el servidor', detail: String(e) }, ms: 0, solicitud: { url, cuerpo } };
    }
    let datos = null;
    try { datos = await resp.json(); } catch { datos = null; }
    return {
        ok: resp.ok,
        status: resp.status,
        datos: aCamel(datos),
        ms: Math.round(performance.now() - inicio),
        solicitud: { url, cuerpo }
    };
}

/** Convierte las llaves a camelCase (por si alguna llega en PascalCase). */
function aCamel(o) {
    if (Array.isArray(o)) return o.map(aCamel);
    if (o && typeof o === 'object') {
        const r = {};
        for (const [k, v] of Object.entries(o)) r[k.charAt(0).toLowerCase() + k.slice(1)] = aCamel(v);
        return r;
    }
    return o;
}

function escapar(t) {
    return String(t ?? '')
        .replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;').replaceAll("'", '&#39;');
}

function claseEstado(status) {
    if (status >= 200 && status < 300) return 'bg-success';
    if (status >= 400 && status < 500) return 'bg-warning text-dark';
    return 'bg-danger';
}

/** Muestra el viaje de la solicitud: endpoint, código HTTP, tiempo, JSON enviado y JSON recibido. */
function mostrarIntercambio(contenedor, r) {
    contenedor.innerHTML = `
        <details class="intercambio mt-3">
            <summary>
                Ver solicitud y respuesta: <code>POST ${escapar(r.solicitud.url)}</code> →
                <span class="badge ${claseEstado(r.status)}">${r.status}</span>
                <span class="text-muted small">en ${r.ms} ms</span>
            </summary>
            <div class="row g-2 mt-1">
                <div class="col-lg-5">
                    <div class="small fw-semibold">JSON enviado por la interfaz</div>
                    <pre class="json">${escapar(JSON.stringify(r.solicitud.cuerpo, null, 2))}</pre>
                </div>
                <div class="col-lg-7">
                    <div class="small fw-semibold">JSON devuelto por el backend</div>
                    <pre class="json">${escapar(JSON.stringify(r.datos, null, 2))}</pre>
                </div>
            </div>
        </details>`;
}

/** Muestra errores de validación (400) o de servicio (404/503) en un recuadro. */
function mostrarError(contenedor, r) {
    const d = r.datos || {};
    let html = `<div class="alert ${r.status === 400 ? 'alert-warning' : 'alert-danger'}">`;
    html += `<div class="fw-semibold">${escapar(d.title || 'Error')} (HTTP ${r.status})</div>`;
    if (d.detail) html += `<div>${escapar(d.detail)}</div>`;
    if (d.errors) {
        html += '<ul class="mb-0 mt-1">';
        for (const [campo, mensajes] of Object.entries(d.errors))
            for (const m of mensajes) html += `<li><strong>${escapar(campo)}:</strong> ${escapar(m)}</li>`;
        html += '</ul>';
    }
    html += '</div>';
    contenedor.innerHTML = html;
}

function porcentaje(v, decimales = 1) {
    return (v * 100).toFixed(decimales) + ' %';
}
