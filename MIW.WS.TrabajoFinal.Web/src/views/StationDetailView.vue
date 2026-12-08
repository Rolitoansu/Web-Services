<script setup>
import { computed, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '../api'
import { auth } from '../auth'
import { showNotice } from '../notice'
import { formatDate, formatDateTime, formatPrice, marginLabel, remissionLabel, saleTypeLabel } from '../utils/format'
import AppIcon from '../components/AppIcon.vue'
import ErrorPage from '../components/ErrorPage.vue'
import FavouriteButton from '../components/FavouriteButton.vue'
import StationStatus from '../components/StationStatus.vue'

const props = defineProps({ id: { type: String, required: true } })
const router = useRouter()

const station = ref(null)
const error = ref(null)

const coordinates = computed(() => station.value && `${station.value.latitude},${station.value.longitude}`)

watch(() => props.id, async id => {
    station.value = null
    error.value = null
    try {
        station.value = await api.get(`/gas-stations/${id}`)
    } catch (e) {
        error.value = e
    }
}, { immediate: true })

async function remove() {
    if (!confirm(`¿Eliminar la estación «${station.value.name}» y todo su histórico de precios?`)) return
    try {
        await api.delete(`/gas-stations/${props.id}`)
        auth.favouriteIds.delete(Number(props.id))
        showNotice('Estación eliminada.')
        router.push('/estaciones-de-servicio')
    } catch (e) {
        alert(e.message)
    }
}
</script>

<template>
    <ErrorPage v-if="error" :code="error.status || 'Error'"
               :title="error.status === 404 ? 'Estación no encontrada' : 'Algo ha salido mal'" :description="error.message" />

    <main v-else-if="station" class="station-detail-layout">
        <nav class="breadcrumbs" aria-label="Migas de pan">
            <RouterLink to="/">Inicio</RouterLink>
            <span aria-hidden="true">/</span>
            <RouterLink to="/estaciones-de-servicio">Estaciones de servicio</RouterLink>
            <span aria-hidden="true">/</span>
            <span aria-current="page">{{ station.name }}</span>
        </nav>

        <section class="station-overview" aria-labelledby="station-title">
            <FavouriteButton v-if="auth.isAuthenticated" :station-id="station.id" />
            <header class="station-overview-header">
                <div class="station-primary-info">
                    <div class="station-brand-icon" aria-hidden="true"><AppIcon name="fuel-pump" /></div>
                    <div>
                        <div class="station-heading">
                            <h1 id="station-title">{{ station.name }}</h1>
                            <span><span>Id</span> {{ station.id }}</span>
                        </div>
                        <address class="station-address">
                            <AppIcon name="map-pin" />
                            <div>
                                <p>{{ station.address }}</p>
                                <p>{{ station.locality }} ({{ station.postalCode }})</p>
                                <p>{{ station.municipality.name }}, Asturias</p>
                            </div>
                        </address>
                    </div>
                    <div class="station-summary-status">
                        <StationStatus :schedule="station.schedule" long />
                        <p class="station-hours">
                            <AppIcon name="clock" />
                            <span>{{ station.schedule }}</span>
                        </p>
                    </div>
                </div>
            </header>

            <div class="admin-actions">
                <a class="button" target="_blank" rel="noopener" :href="`https://www.google.com/maps/search/?api=1&query=${coordinates}`">
                    <AppIcon name="map" /> Ver en Google Maps
                </a>
                <a class="button" target="_blank" rel="noopener"
                   :href="`https://www.openstreetmap.org/?mlat=${station.latitude}&mlon=${station.longitude}#map=17/${station.latitude}/${station.longitude}`">
                    <AppIcon name="map-pin" /> OpenStreetMap
                </a>
                <template v-if="auth.isAdmin">
                    <RouterLink class="button" :to="`/estaciones-de-servicio/${station.id}/editar`"><AppIcon name="pencil" /> Editar</RouterLink>
                    <button type="button" class="button button-danger" @click="remove">Eliminar</button>
                </template>
            </div>
        </section>

        <div class="station-detail-columns">
            <div class="station-detail-sections">
                <section class="available-fuels" aria-labelledby="station-fuels-title">
                    <header class="section-heading">
                        <AppIcon name="fuel-pump" />
                        <h2 id="station-fuels-title">Precios actuales</h2>
                    </header>
                    <ul v-if="station.prices.length" class="fuel-card-list">
                        <li v-for="p in station.prices" :key="p.fuelId" class="fuel-card">
                            <span>{{ p.fuelName }}</span>
                            <strong>{{ formatPrice(p.price) }}</strong>
                            <small>{{ formatDate(p.date) }}</small>
                        </li>
                    </ul>
                    <p v-else>Esta estación no tiene precios registrados.</p>
                </section>
            </div>

            <aside class="station-aside" aria-label="Datos técnicos">
                <section class="technical-card">
                    <header><h2>Datos técnicos</h2></header>
                    <dl>
                        <div><dt>Tipo de venta</dt><dd>{{ saleTypeLabel(station.saleType) }}</dd></div>
                        <div><dt>Margen de la vía</dt><dd>{{ marginLabel(station.margin) }}</dd></div>
                        <div><dt>Remisión de datos</dt><dd>{{ remissionLabel(station.remission) }}</dd></div>
                        <div><dt>Coordenadas</dt><dd>{{ coordinates }}</dd></div>
                        <div><dt>Última actualización</dt><dd>{{ formatDateTime(station.lastUpdate) }}</dd></div>
                        <div v-if="station.extCode"><dt>Código del Ministerio</dt><dd>{{ station.extCode }}</dd></div>
                    </dl>
                </section>
                <div class="station-notice">
                    <p>Los precios proceden del Ministerio o de la última actualización de un administrador. Confírmalos en la estación antes de repostar.</p>
                </div>
            </aside>
        </div>
    </main>
</template>
