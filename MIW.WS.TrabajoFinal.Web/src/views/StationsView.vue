<script setup>
import { computed, onMounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api, getAll } from '../api'
import { auth } from '../auth'
import AppIcon from '../components/AppIcon.vue'
import PaginationNav from '../components/PaginationNav.vue'
import StationCard from '../components/StationCard.vue'

const PAGE_SIZE = 12

const route = useRoute()
const router = useRouter()

const municipalities = ref([])
const fuels = ref([])
const result = ref({ items: [], page: 1, totalItems: 0, totalPages: 0 })
const loading = ref(false)
const error = ref('')
const filtersOpen = ref(false)

const filters = reactive({ search: '', municipalityId: '', fuelId: '', sort: 'name-asc' })

const fuelName = computed(() => fuels.value.find(f => String(f.id) === String(route.query.fuelId))?.name)

function readQuery() {
    filters.search = route.query.search ?? ''
    filters.municipalityId = route.query.municipalityId ?? ''
    filters.fuelId = route.query.fuelId ?? ''
    filters.sort = route.query.sort ?? 'name-asc'
}

function applyFilters(page = 1) {
    if (!filters.fuelId && filters.sort.startsWith('price')) filters.sort = 'name-asc'
    const query = { ...filters, page }
    for (const key of Object.keys(query)) if (query[key] === '' || (key === 'page' && page === 1)) delete query[key]
    if (query.sort === 'name-asc') delete query.sort
    filtersOpen.value = false
    router.push({ query })
}

async function load() {
    if (route.name !== 'stations') return
    readQuery()
    loading.value = true
    error.value = ''
    try {
        result.value = await api.get('/gas-stations', { ...route.query, limit: PAGE_SIZE })
    } catch (e) {
        error.value = e.fullMessage ?? e.message
        result.value = { items: [], page: 1, totalItems: 0, totalPages: 0 }
    } finally {
        loading.value = false
    }
}

onMounted(async () => {
    try {
        ;[municipalities.value, fuels.value] = await Promise.all([
            getAll('/municipalities', { sort: 'name-asc' }),
            getAll('/fuels', { sort: 'name-asc' })
        ])
    } catch (e) {
        error.value = e.message
    }
})

watch(() => route.query, load, { immediate: true })
</script>

<template>
    <div class="stations-layout">
        <div class="filter-overlay" :class="{ visible: filtersOpen }" aria-hidden="true" @click="filtersOpen = false"></div>

        <aside id="asideFiltros" class="filters-panel" :class="{ abierto: filtersOpen }" aria-label="Filtros">
            <div>
                <header>
                    <AppIcon name="sliders-horizontal" />
                    <h2 id="filters-title">Filtros</h2>
                    <button type="button" class="filter-toggle filter-close" aria-label="Cerrar filtros" @click="filtersOpen = false">×</button>
                </header>

                <form aria-labelledby="filters-title" @submit.prevent="applyFilters()">
                    <div>
                        <label for="filtro_buscador">Buscar</label>
                        <div class="filter-search-control">
                            <div><AppIcon name="search" /></div>
                            <input id="filtro_buscador" v-model="filters.search" type="text" placeholder="Rótulo, localidad o dirección" />
                        </div>
                    </div>

                    <fieldset>
                        <legend class="filter-section-title">Ubicación</legend>
                        <label for="filtro_municipio">Municipio</label>
                        <select id="filtro_municipio" v-model="filters.municipalityId" @change="applyFilters()">
                            <option value="">Indiferente</option>
                            <option v-for="m in municipalities" :key="m.id" :value="String(m.id)">{{ m.name }} ({{ m.gasStationCount }})</option>
                        </select>
                    </fieldset>

                    <fieldset>
                        <legend class="filter-section-title">Combustible</legend>
                        <label for="filtro_combustible">Solo estaciones que venden</label>
                        <select id="filtro_combustible" v-model="filters.fuelId" @change="applyFilters()">
                            <option value="">Cualquiera</option>
                            <option v-for="f in fuels" :key="f.id" :value="String(f.id)">{{ f.name }}</option>
                        </select>
                    </fieldset>

                    <div>
                        <label for="ordenacion">Ordenar por</label>
                        <select id="ordenacion" v-model="filters.sort" @change="applyFilters()">
                            <option value="name-asc">Nombre (A-Z)</option>
                            <option value="name-desc">Nombre (Z-A)</option>
                            <option value="price-asc" :disabled="!filters.fuelId">Precio: más barato primero</option>
                            <option value="price-desc" :disabled="!filters.fuelId">Precio: más caro primero</option>
                        </select>
                        <small v-if="!filters.fuelId">Elige un combustible para ordenar por precio.</small>
                    </div>

                    <button type="submit" class="button-primary">Aplicar filtros</button>
                    <RouterLink class="button" to="/estaciones-de-servicio">Limpiar filtros</RouterLink>
                </form>
            </div>
        </aside>

        <main class="stations-results">
            <nav class="breadcrumbs" aria-label="Migas de pan">
                <RouterLink to="/">Inicio</RouterLink>
                <span aria-hidden="true">/</span>
                <span aria-current="page">Estaciones de servicio</span>
            </nav>

            <div class="stations-toolbar">
                <div>
                    <h1>Estaciones de servicio</h1>
                    <p>{{ result.totalItems }} estaciones encontradas<template v-if="fuelName"> que venden {{ fuelName }}</template></p>
                </div>
                <div class="admin-actions">
                    <RouterLink v-if="auth.isAdmin" class="button button-primary" to="/estaciones-de-servicio/nueva">Nueva estación</RouterLink>
                    <button type="button" class="filter-toggle" :aria-expanded="filtersOpen" aria-controls="asideFiltros" @click="filtersOpen = !filtersOpen">
                        <AppIcon name="sliders-horizontal" />
                        <span>Filtros</span>
                    </button>
                </div>
            </div>

            <h2 class="visually-hidden">Resultados</h2>
            <p v-if="error" class="form-error" role="alert">{{ error }}</p>

            <div class="station-list" :aria-busy="loading">
                <section v-if="!loading && !error && result.totalItems === 0" class="station-feedback empty-state">
                    <div>
                        <AppIcon name="search-x" />
                        <h2>No hay estaciones con esos filtros</h2>
                        <p>Prueba con otra búsqueda o quita algún filtro.</p>
                        <RouterLink class="button" to="/estaciones-de-servicio">Ver todas</RouterLink>
                    </div>
                </section>
                <StationCard v-for="station in result.items" :key="station.id" :station="station" :fuel-name="fuelName" />
            </div>

            <PaginationNav :page="result.page" :total-pages="result.totalPages" @change="applyFilters" />
        </main>
    </div>
</template>
