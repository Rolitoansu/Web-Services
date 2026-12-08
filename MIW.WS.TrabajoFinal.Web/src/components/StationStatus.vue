<script setup>
import { computed } from 'vue'
import { isOpen } from '../utils/schedule'

const props = defineProps({ schedule: String, long: Boolean })
const open = computed(() => isOpen(props.schedule))
</script>

<template>
    <div v-if="open !== null" class="station-status" :class="open ? 'is-open' : 'is-closed'">
        <span class="station-status-icon" aria-hidden="true"></span>
        <span>{{ open ? 'Abierta' : 'Cerrada' }}{{ long ? ' ahora' : '' }}</span>
    </div>
</template>
