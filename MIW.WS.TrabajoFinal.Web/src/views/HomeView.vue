<script setup>
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '../api'
import AppIcon from '../components/AppIcon.vue'
import StationCard from '../components/StationCard.vue'

const FEATURED_FUELS = ['GOA', 'G95E5']

const router = useRouter()
const search = ref('')
const cheapest = ref([])
const totalStations = ref(0)
const totalMunicipalities = ref(0)
const error = ref('')

onMounted(async () => {
    try {
        const fuels = (await api.get('/fuels', { limit: 100 })).items
        for (const code of FEATURED_FUELS) {
            const fuel = fuels.find(f => f.code === code)
            if (!fuel) continue
            const result = await api.get('/gas-stations', { fuelId: fuel.id, sort: 'price-asc', limit: 3 })
            cheapest.value.push({ fuel, stations: result.items })
        }
        totalStations.value = (await api.get('/gas-stations', { limit: 1 })).totalItems
        totalMunicipalities.value = (await api.get('/municipalities', { limit: 1 })).totalItems
    } catch (e) {
        error.value = e.message
    }
})

function searchStations() {
    router.push({ path: '/estaciones-de-servicio', query: { search: search.value } })
}
</script>

<template>
    <main class="home-layout">
        <div class="home-primary">
            <section class="home-hero">
                <div>
                    <h1>Encuentra el combustible más barato de Asturias</h1>
                    <p>
                        Compara los precios de las {{ totalStations }} estaciones de servicio de los
                        {{ totalMunicipalities }} municipios asturianos con los datos oficiales del Ministerio.
                    </p>
                    <div>
                        <form class="home-search" @submit.prevent="searchStations">
                            <div>
                                <AppIcon name="search" />
                                <label for="busqueda" class="visually-hidden">Buscar</label>
                                <input id="busqueda" v-model="search" type="text" required placeholder="Rótulo, localidad o dirección..." />
                            </div>
                            <button type="submit">Buscar</button>
                        </form>
                        <div class="popular-searches">
                            <span>Búsquedas populares:</span>
                            <RouterLink v-for="city in ['Oviedo', 'Gijón', 'Avilés']" :key="city"
                                        :to="{ path: '/estaciones-de-servicio', query: { search: city } }">{{ city }}</RouterLink>
                        </div>
                    </div>
                </div>
            </section>

            <p v-if="error" class="form-error" role="alert">{{ error }}</p>

            <section v-for="group in cheapest" :key="group.fuel.id" class="cheapest-group">
                <div class="nearby-heading">
                    <AppIcon name="fuel-pump" />
                    <h2>{{ group.fuel.name }} más barato hoy</h2>
                </div>
                <div class="station-list">
                    <StationCard v-for="station in group.stations" :key="station.id" :station="station" :fuel-name="group.fuel.name" />
                    <p v-if="group.stations.length === 0" class="form-info">Todavía no hay precios cargados para este combustible.</p>
                </div>
                <RouterLink :to="{ path: '/estaciones-de-servicio', query: { fuelId: group.fuel.id, sort: 'price-asc' } }">
                    Ver todas ordenadas por precio
                </RouterLink>
            </section>
        </div>

        <aside class="home-highlights">
            <section class="highlight-card highlight-card-updates">
                <div><AppIcon name="refresh-cw" /></div>
                <h3>Datos oficiales</h3>
                <p>Las estaciones y sus precios proceden de la API pública del Ministerio y los administradores pueden mantenerlos al día.</p>
            </section>
            <section class="highlight-card highlight-card-favorites">
                <div><AppIcon name="heart" /></div>
                <h3>Favoritos</h3>
                <p>Guarda tus estaciones habituales para comprobar el precio de un vistazo antes de salir de casa.</p>
            </section>
            <section class="highlight-card highlight-card-history">
                <div><AppIcon name="map" /></div>
                <h3>Filtra por municipio</h3>
                <p>Busca por rótulo o localidad, filtra por municipio y combustible y ordena por precio para encontrar la mejor opción.</p>
            </section>
        </aside>
    </main>
</template>
