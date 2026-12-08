<script setup>
import { ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '../api'
import PaginationNav from '../components/PaginationNav.vue'

const route = useRoute()
const router = useRouter()

const result = ref({ items: [], page: 1, totalItems: 0, totalPages: 0 })
const search = ref('')
const newName = ref('')
const names = ref({})
const message = ref(null)

async function load() {
    if (route.name !== 'admin-municipalities') return
    search.value = route.query.search ?? ''
    try {
        result.value = await api.get('/municipalities', { search: route.query.search, page: route.query.page, sort: 'name-asc', limit: 15 })
        names.value = Object.fromEntries(result.value.items.map(m => [m.id, m.name]))
    } catch (e) {
        message.value = { type: 'error', text: e.message }
    }
}

watch(() => route.query, load, { immediate: true })

async function run(action, text) {
    try {
        await action()
        message.value = { type: 'success', text }
        await load()
    } catch (e) {
        message.value = { type: 'error', text: e.fullMessage }
    }
}

function create() {
    const name = newName.value.trim()
    if (!name) return
    run(() => api.post('/municipalities', { name }), `Municipio «${name}» creado.`).then(() => (newName.value = ''))
}

const rename = m => run(() => api.patch(`/municipalities/${m.id}`, { name: names.value[m.id].trim() }), 'Municipio actualizado.')

const remove = m => {
    if (confirm(`¿Eliminar el municipio ${m.name}?`)) run(() => api.delete(`/municipalities/${m.id}`), 'Municipio eliminado.')
}
</script>

<template>
    <main class="page-content">
        <nav class="breadcrumbs" aria-label="Migas de pan">
            <RouterLink to="/">Inicio</RouterLink>
            <span aria-hidden="true">/</span>
            <span>Administración</span>
            <span aria-hidden="true">/</span>
            <span aria-current="page">Municipios</span>
        </nav>

        <div class="page-heading">
            <div>
                <h1>Municipios</h1>
                <p>{{ result.totalItems }} municipios. Solo se pueden eliminar los que no tienen estaciones.</p>
            </div>
            <form class="inline-form" @submit.prevent="router.push({ query: search ? { search } : {} })">
                <div>
                    <label for="search">Buscar</label>
                    <input id="search" v-model="search" placeholder="Nombre del municipio" />
                </div>
                <button type="submit">Buscar</button>
            </form>
        </div>

        <p v-if="message" :class="message.type === 'error' ? 'form-error' : 'form-success'" role="status">{{ message.text }}</p>

        <form class="surface-card padded inline-form add-form" @submit.prevent="create">
            <div>
                <label for="new-name">Nuevo municipio</label>
                <input id="new-name" v-model="newName" required maxlength="100" placeholder="Nombre" />
            </div>
            <button type="submit" class="button-primary">Añadir municipio</button>
        </form>

        <div class="surface-card table-scroll">
            <table>
                <thead>
                    <tr><th scope="col">Id</th><th scope="col">Nombre</th><th scope="col">Estaciones</th><th scope="col">Acciones</th></tr>
                </thead>
                <tbody>
                    <tr v-for="m in result.items" :key="m.id">
                        <td>{{ m.id }}</td>
                        <td>
                            <form class="inline-form" @submit.prevent="rename(m)">
                                <input v-model="names[m.id]" required maxlength="100" :aria-label="`Nombre de ${m.name}`" />
                                <button type="submit" :disabled="names[m.id] === m.name">Guardar</button>
                            </form>
                        </td>
                        <td><RouterLink :to="{ path: '/estaciones-de-servicio', query: { municipalityId: m.id } }">{{ m.gasStationCount }}</RouterLink></td>
                        <td>
                            <button type="button" class="button-danger" :disabled="m.gasStationCount > 0"
                                    :title="m.gasStationCount > 0 ? 'Tiene estaciones: no se puede eliminar' : 'Eliminar'" @click="remove(m)">Eliminar</button>
                        </td>
                    </tr>
                    <tr v-if="result.totalItems === 0"><td colspan="4">No hay municipios con esa búsqueda.</td></tr>
                </tbody>
            </table>
        </div>

        <PaginationNav :page="result.page" :total-pages="result.totalPages" @change="page => router.push({ query: { ...route.query, page } })" />
    </main>
</template>
