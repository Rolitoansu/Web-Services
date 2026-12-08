<script setup>
import { computed } from 'vue'

const props = defineProps({
    page: { type: Number, required: true },
    totalPages: { type: Number, required: true }
})
const emit = defineEmits(['change'])

const pages = computed(() => {
    const start = Math.max(1, props.page - 2)
    const end = Math.min(props.totalPages, props.page + 2)
    return Array.from({ length: end - start + 1 }, (_, i) => start + i)
})

const go = page => {
    if (page >= 1 && page <= props.totalPages && page !== props.page) emit('change', page)
}
</script>

<template>
    <nav v-if="totalPages > 1" class="pagination" aria-label="Paginación">
        <ul class="pagination-list">
            <li><button type="button" class="pagination-link" :disabled="page === 1" @click="go(1)">Primera</button></li>
            <li><button type="button" class="pagination-link" :disabled="page === 1" @click="go(page - 1)">←</button></li>
            <li v-if="pages[0] > 1"><span aria-hidden="true">…</span></li>
            <li v-for="p in pages" :key="p">
                <button type="button" class="pagination-link" :class="{ 'is-current': p === page }"
                        :aria-current="p === page ? 'page' : null" @click="go(p)">{{ p }}</button>
            </li>
            <li v-if="pages[pages.length - 1] < totalPages"><span aria-hidden="true">…</span></li>
            <li><button type="button" class="pagination-link" :disabled="page === totalPages" @click="go(page + 1)">→</button></li>
            <li><button type="button" class="pagination-link" :disabled="page === totalPages" @click="go(totalPages)">Última</button></li>
        </ul>
    </nav>
</template>
