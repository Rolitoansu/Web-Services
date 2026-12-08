<script setup>
import { computed, ref } from 'vue'
import { api } from '../api'
import { auth } from '../auth'
import AppIcon from './AppIcon.vue'

const props = defineProps({ stationId: { type: Number, required: true } })

const busy = ref(false)
const isFavourite = computed(() => auth.favouriteIds.has(props.stationId))
const label = computed(() => (isFavourite.value ? 'Quitar de favoritas' : 'Añadir a favoritas'))

async function toggle() {
    busy.value = true
    const path = `/users/favourites/gas-stations/${props.stationId}`
    try {
        if (isFavourite.value) {
            await api.delete(path)
            auth.favouriteIds.delete(props.stationId)
        } else {
            await api.post(path)
            auth.favouriteIds.add(props.stationId)
        }
    } catch (e) {
        alert(e.message)
    } finally {
        busy.value = false
    }
}
</script>

<template>
    <button type="button" class="favorite-button" :disabled="busy" :aria-pressed="isFavourite"
            :aria-label="label" :title="label" @click="toggle">
        <AppIcon name="heart" :class="isFavourite ? 'favorita-activa' : 'favorita-inactiva'" />
    </button>
</template>
