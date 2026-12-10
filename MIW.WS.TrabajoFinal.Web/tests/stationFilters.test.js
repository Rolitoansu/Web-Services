import assert from 'node:assert/strict'
import test from 'node:test'
import { readStationFilters, stationQuery } from '../src/utils/stationFilters.js'

test('una búsqueda desde portada elimina espacios sobrantes y conserva las palabras', () => {
    assert.deepEqual(stationQuery({ search: '  Repsol   Oviedo  ' }), { search: 'Repsol Oviedo' })
})

test('combustible, municipio y orden se conservan al pasar de página', () => {
    assert.deepEqual(
        stationQuery({ search: '33201', municipalityId: '24', fuelId: '6', sort: 'price-asc' }, 3),
        {
            search: '33201',
            municipalityId: '24',
            fuelId: '6',
            sort: 'price-asc',
            page: '3',
        },
    )
})

test('quitar el combustible también quita la ordenación por precio', () => {
    assert.deepEqual(stationQuery({ fuelId: '', sort: 'price-asc' }), {})
})

test('una URL con parámetros repetidos usa el primer valor y descarta identificadores inválidos', () => {
    assert.deepEqual(
        readStationFilters({
            search: ['Gijón', 'Oviedo'],
            municipalityId: '-1',
            fuelId: 'no',
            sort: 'unknown',
        }),
        {
            search: 'Gijón',
            municipalityId: '',
            fuelId: '',
            sort: 'name-asc',
        },
    )
})

test('no se envían páginas negativas, decimales ni valores ajenos a los filtros', () => {
    for (const page of [-1, 0, 1.5, 'abc']) {
        assert.deepEqual(stationQuery({ search: 'Avilés', unknown: 'discard' }, page), {
            search: 'Avilés',
        })
    }
})
