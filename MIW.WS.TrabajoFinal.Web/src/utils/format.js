const priceFormat = new Intl.NumberFormat('es-ES', {
    minimumFractionDigits: 3,
    maximumFractionDigits: 3,
})
const dateFormat = new Intl.DateTimeFormat('es-ES', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
})
const dateTimeFormat = new Intl.DateTimeFormat('es-ES', { dateStyle: 'short', timeStyle: 'short' })

export const formatPrice = (value) => `${priceFormat.format(value)} €`
export const formatDate = (value) => dateFormat.format(new Date(value))
export const formatDateTime = (value) => dateTimeFormat.format(new Date(value))

export const saleTypeLabel = (code) =>
    code === 'R' ? 'Venta restringida a socios' : 'Venta al público'

export const marginLabel = (code) =>
    ({ D: 'Margen derecho', I: 'Margen izquierdo' })[code] ?? 'No aplica'

export const remissionLabel = (code) =>
    code?.toLowerCase() === 'om' ? 'Otros medios (OM)' : 'Directa al Ministerio (DM)'
