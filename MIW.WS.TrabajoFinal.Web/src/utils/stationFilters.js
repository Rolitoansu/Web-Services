// La URL es la fuente de los filtros: se puede compartir y recuperar con Atrás.
const firstValue = (value) => (Array.isArray(value) ? value[0] : value)
const text = (value) =>
    String(firstValue(value) ?? '')
        .trim()
        .replace(/\s+/g, ' ')
const identifier = (value) => (/^[1-9]\d*$/.test(text(value)) ? text(value) : '')
const SORTS = ['name-asc', 'name-desc', 'price-asc', 'price-desc']

export function readStationFilters(query = {}) {
    const fuelId = identifier(query.fuelId)
    let sort = text(query.sort)
    if (!SORTS.includes(sort) || (!fuelId && sort.startsWith('price-'))) sort = 'name-asc'
    return {
        search: text(query.search),
        municipalityId: identifier(query.municipalityId),
        fuelId,
        sort,
    }
}

export function stationQuery(filters, page = 1) {
    const query = readStationFilters(filters)
    const number = Number(firstValue(page))
    if (Number.isSafeInteger(number) && number > 1) query.page = String(number)
    if (query.sort === 'name-asc') delete query.sort
    return Object.fromEntries(Object.entries(query).filter(([, value]) => value !== ''))
}
