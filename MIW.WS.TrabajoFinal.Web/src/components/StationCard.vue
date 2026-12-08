<script setup>
import { auth } from '../auth'
import { formatPrice } from '../utils/format'
import AppIcon from './AppIcon.vue'
import FavouriteButton from './FavouriteButton.vue'
import StationStatus from './StationStatus.vue'

defineProps({
    station: { type: Object, required: true },
    fuelName: String
})
</script>

<template>
    <article class="station-card">
        <FavouriteButton v-if="auth.isAuthenticated" :station-id="station.id" class="station-favorite-button" />
        <RouterLink :to="`/estaciones-de-servicio/${station.id}`">
            <div>
                <header class="station-summary">
                    <div class="station-name">
                        <AppIcon name="fuel-pump" />
                        <h3>{{ station.name }}</h3>
                    </div>
                </header>

                <div class="station-location">
                    <address>
                        <AppIcon name="map-pin" />
                        <div>
                            <p>{{ station.address }}</p>
                            <p>{{ station.locality }}, {{ station.postalCode }}</p>
                            <p>{{ station.municipality.name }}, Asturias</p>
                        </div>
                    </address>

                    <div class="station-state-and-hours">
                        <StationStatus :schedule="station.schedule" />
                        <div class="station-hours-row">
                            <AppIcon name="clock" />
                            <span>{{ station.schedule }}</span>
                        </div>
                    </div>
                </div>

                <div v-if="station.price != null" class="station-prices">
                    <p>Precio actual</p>
                    <div>
                        <div class="station-price">
                            <span>{{ fuelName }}</span>
                            <strong>{{ formatPrice(station.price) }}</strong>
                        </div>
                    </div>
                </div>
            </div>
        </RouterLink>
    </article>
</template>
