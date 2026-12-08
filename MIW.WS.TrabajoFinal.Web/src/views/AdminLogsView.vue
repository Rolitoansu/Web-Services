<script setup>
import { reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '../api'
import { formatDateTime } from '../utils/format'
import PaginationNav from '../components/PaginationNav.vue'

const route = useRoute()
const router = useRouter()

const result = ref({ items: [], page: 1, totalItems: 0, totalPages: 0 })
const filters = reactive({ level: '', service: '', from: '', to: '' })
const error = ref('')

async function load() {
    if (route.name !== 'admin-logs') return
    for (const key of Object.keys(filters)) filters[key] = route.query[key] ?? ''
    error.value = ''
    try {
        result.value = await api.get('/logs', { ...route.query, limit: 25 })
    } catch (e) {
        error.value = e.message
    }
}

watch(() => route.query, load, { immediate: true })

function applyFilters() {
    const query = Object.fromEntries(Object.entries(filters).filter(([, value]) => value))
    router.push({ query })
}
</script>

<template>
    <main class="page-content">
        <nav class="breadcrumbs" aria-label="Migas de pan">
            <RouterLink to="/">Inicio</RouterLink>
            <span aria-hidden="true">/</span>
            <span>Administración</span>
            <span aria-hidden="true">/</span>
            <span aria-current="page">Logs</span>
        </nav>

        <div class="page-heading">
            <div>
                <h1>Logs</h1>
                <p>{{ result.totalItems }} registros, los más recientes primero.</p>
            </div>
            <form class="inline-form" @submit.prevent="applyFilters">
                <div>
                    <label for="level">Nivel</label>
                    <select id="level" v-model="filters.level" @change="applyFilters">
                        <option value="">Todos</option>
                        <option value="Information">Información</option>
                        <option value="Warning">Aviso</option>
                        <option value="Error">Error</option>
                    </select>
                </div>
                <div>
                    <label for="service">Servicio</label>
                    <input id="service" v-model="filters.service" placeholder="auth, api..." />
                </div>
                <div>
                    <label for="from">Desde</label>
                    <input id="from" v-model="filters.from" type="datetime-local" />
                </div>
                <div>
                    <label for="to">Hasta</label>
                    <input id="to" v-model="filters.to" type="datetime-local" />
                </div>
                <button type="submit">Filtrar</button>
                <button type="button" @click="load">Actualizar</button>
            </form>
        </div>

        <p v-if="error" class="form-error" role="alert">{{ error }}</p>

        <div class="surface-card table-scroll">
            <table>
                <thead>
                    <tr><th scope="col">Fecha</th><th scope="col">Nivel</th><th scope="col">Servicio</th><th scope="col">Petición</th><th scope="col">Mensaje</th></tr>
                </thead>
                <tbody>
                    <tr v-for="log in result.items" :key="log.id">
                        <td>{{ formatDateTime(log.date) }}</td>
                        <td><span class="badge" :class="{ 'badge-admin': log.level !== 'Information' }">{{ log.level }}</span></td>
                        <td>{{ log.service }}</td>
                        <td>{{ log.method }} {{ log.resource }}</td>
                        <td class="log-message">{{ log.message }}</td>
                    </tr>
                    <tr v-if="result.totalItems === 0"><td colspan="5">No hay registros con esos filtros.</td></tr>
                </tbody>
            </table>
        </div>

        <PaginationNav :page="result.page" :total-pages="result.totalPages" @change="page => router.push({ query: { ...route.query, page } })" />
    </main>
</template>
