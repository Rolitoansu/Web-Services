<script setup>
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '../api'
import { auth } from '../auth'
import AppIcon from '../components/AppIcon.vue'
import PaginationNav from '../components/PaginationNav.vue'
import StationCard from '../components/StationCard.vue'

const route = useRoute()
const router = useRouter()

const result = ref({ items: [], page: 1, totalItems: 0, totalPages: 0 })
const sort = ref('name-asc')
const error = ref('')

watch(() => route.query, async query => {
    if (route.name !== 'favourites') return
    sort.value = query.sort ?? 'name-asc'
    try {
        result.value = await api.get('/users/favourites/gas-stations', { sort: sort.value, page: query.page, limit: 12 })
    } catch (e) {
        error.value = e.message
    }
}, { immediate: true })

const visible = computed(() => result.value.items.filter(f => auth.favouriteIds.has(f.gasStation.id)))

const changeSort = () => router.push({ query: { sort: sort.value } })
const changePage = page => router.push({ query: { ...route.query, page } })
</script>

<template>
    <div class="favorites-content">
        <nav class="breadcrumbs" aria-label="Migas de pan">
            <RouterLink to="/">Inicio</RouterLink>
            <span aria-hidden="true">/</span>
            <RouterLink to="/perfil">Perfil</RouterLink>
            <span aria-hidden="true">/</span>
            <span aria-current="page">Estaciones favoritas</span>
        </nav>

        <div class="favorites-heading">
            <div>
                <h1>Tus estaciones favoritas</h1>
                <p>Consulta de un vistazo las estaciones en las que repostas habitualmente.</p>
            </div>
            <div v-if="result.totalItems > 0" class="inline-form">
                <div>
                    <label for="sort">Ordenar por</label>
                    <select id="sort" v-model="sort" @change="changeSort">
                        <option value="name-asc">Nombre (A-Z)</option>
                        <option value="name-desc">Nombre (Z-A)</option>
                        <option value="added-desc">Añadidas recientemente</option>
                        <option value="added-asc">Añadidas hace más tiempo</option>
                    </select>
                </div>
            </div>
        </div>

        <p v-if="error" class="form-error" role="alert">{{ error }}</p>

        <main class="favorites-list">
            <div>
                <section v-if="!error && result.totalItems === 0" class="favorite-empty-state">
                    <div><AppIcon name="heart" /></div>
                    <div>
                        <h2>Aún no tienes estaciones favoritas</h2>
                        <p>Pulsa el corazón de cualquier estación para guardarla aquí.</p>
                    </div>
                    <RouterLink class="button button-primary" to="/estaciones-de-servicio">Buscar estaciones</RouterLink>
                </section>
                <StationCard v-for="f in visible" :key="f.gasStation.id" :station="f.gasStation" />
            </div>
            <PaginationNav :page="result.page" :total-pages="result.totalPages" @change="changePage" />
        </main>
    </div>
</template>
