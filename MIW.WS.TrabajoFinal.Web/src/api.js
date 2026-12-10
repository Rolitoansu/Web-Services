const BASE_URL = '/api/v1'

let token = localStorage.getItem('token')
let onUnauthorized = () => {}

export function setToken(value) {
    token = value
    if (value) localStorage.setItem('token', value)
    else localStorage.removeItem('token')
}

export function getToken() {
    return token
}

export function setUnauthorizedHandler(handler) {
    onUnauthorized = handler
}

export class ApiError extends Error {
    constructor(status, message, errors = {}) {
        super(message)
        this.status = status
        this.errors = errors
    }

    get fullMessage() {
        const details = Object.values(this.errors).flat()
        return [this.message, ...details].join(' ')
    }
}

const defaultMessages = {
    401: 'Tu sesión ha caducado. Vuelve a iniciar sesión.',
    403: 'No tienes permiso para realizar esta acción.',
    404: 'El recurso solicitado no existe.',
}

async function request(method, path, { query, body } = {}) {
    const url = new URL(BASE_URL + path, window.location.origin)
    for (const [key, value] of Object.entries(query ?? {})) {
        if (value !== undefined && value !== null && value !== '') url.searchParams.set(key, value)
    }

    const headers = {}
    if (body !== undefined) headers['Content-Type'] = 'application/json'
    if (token) headers.Authorization = `Bearer ${token}`

    let response
    try {
        response = await fetch(url, {
            method,
            headers,
            body: body === undefined ? undefined : JSON.stringify(body),
        })
    } catch {
        throw new ApiError(0, 'No se ha podido conectar con el servidor.')
    }

    if (response.status === 401 && token) onUnauthorized()

    if (!response.ok) {
        let data = {}
        try {
            data = await response.json()
        } catch {
            // respuesta sin cuerpo JSON
        }
        const message =
            data.detail ??
            data.message ??
            defaultMessages[response.status] ??
            'No se ha podido completar la operación.'
        throw new ApiError(response.status, message, data.errors)
    }

    const text = await response.text()
    return text ? JSON.parse(text) : null
}

export const api = {
    get: (path, query) => request('GET', path, { query }),
    post: (path, body) => request('POST', path, { body }),
    put: (path, body) => request('PUT', path, { body }),
    patch: (path, body) => request('PATCH', path, { body }),
    delete: (path) => request('DELETE', path),
}

// Recorre todas las páginas de un listado paginado.
export async function getAll(path, query = {}) {
    const items = []
    for (let page = 1; ; page++) {
        const result = await api.get(path, { ...query, page, limit: 100 })
        items.push(...result.items)
        if (page >= result.totalPages) return items
    }
}
