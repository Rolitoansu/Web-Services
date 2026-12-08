<script setup>
import { reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '../api'
import { auth } from '../auth'
import PaginationNav from '../components/PaginationNav.vue'

const route = useRoute()
const router = useRouter()

const result = ref({ items: [], page: 1, totalItems: 0, totalPages: 0 })
const filters = reactive({ search: '', role: '' })
const message = ref(null)

async function load() {
    if (route.name !== 'admin-users') return
    filters.search = route.query.search ?? ''
    filters.role = route.query.role ?? ''
    try {
        result.value = await api.get('/users', { ...route.query, limit: 15 })
    } catch (e) {
        message.value = { type: 'error', text: e.message }
    }
}

watch(() => route.query, load, { immediate: true })

function applyFilters() {
    const query = {}
    if (filters.search) query.search = filters.search
    if (filters.role) query.role = filters.role
    router.push({ query })
}

async function run(action, text) {
    try {
        await action()
        message.value = { type: 'success', text }
        await load()
    } catch (e) {
        message.value = { type: 'error', text: e.message }
    }
}

const toggleRole = user => {
    const role = user.role === 'Admin' ? 'User' : 'Admin'
    run(() => api.patch(`/users/${user.id}/role`, { role }), `Rol de ${user.email} actualizado a ${role}.`)
}

const removeUser = user => {
    if (confirm(`¿Eliminar al usuario ${user.email}?`)) run(() => api.delete(`/users/${user.id}`), 'Usuario eliminado.')
}
</script>

<template>
    <main class="page-content">
        <nav class="breadcrumbs" aria-label="Migas de pan">
            <RouterLink to="/">Inicio</RouterLink>
            <span aria-hidden="true">/</span>
            <span>Administración</span>
            <span aria-hidden="true">/</span>
            <span aria-current="page">Usuarios</span>
        </nav>

        <div class="page-heading">
            <div>
                <h1>Usuarios</h1>
                <p>{{ result.totalItems }} usuarios registrados. Los cambios de rol se aplican en su siguiente petición.</p>
            </div>
            <form class="inline-form" @submit.prevent="applyFilters">
                <div>
                    <label for="search">Buscar</label>
                    <input id="search" v-model="filters.search" placeholder="Nombre o correo" />
                </div>
                <div>
                    <label for="role">Rol</label>
                    <select id="role" v-model="filters.role" @change="applyFilters">
                        <option value="">Todos</option>
                        <option value="User">Usuario</option>
                        <option value="Admin">Administrador</option>
                    </select>
                </div>
                <button type="submit">Filtrar</button>
            </form>
        </div>

        <p v-if="message" :class="message.type === 'error' ? 'form-error' : 'form-success'" role="status">{{ message.text }}</p>

        <div class="surface-card table-scroll">
            <table>
                <thead>
                    <tr><th scope="col">Nombre</th><th scope="col">Correo</th><th scope="col">Alta</th><th scope="col">Rol</th><th scope="col">Acciones</th></tr>
                </thead>
                <tbody>
                    <tr v-for="u in result.items" :key="u.id">
                        <td>{{ u.name }} <template v-if="u.id === auth.user.id">(tú)</template></td>
                        <td>{{ u.email }}</td>
                        <td>{{ new Date(u.createdAt).toLocaleDateString('es-ES') }}</td>
                        <td><span class="badge" :class="{ 'badge-admin': u.role === 'Admin' }">{{ u.role === 'Admin' ? 'Administrador' : 'Usuario' }}</span></td>
                        <td>
                            <div v-if="u.id !== auth.user.id" class="admin-actions">
                                <button type="button" @click="toggleRole(u)">{{ u.role === 'Admin' ? 'Quitar admin' : 'Hacer admin' }}</button>
                                <button type="button" class="button-danger" @click="removeUser(u)">Eliminar</button>
                            </div>
                        </td>
                    </tr>
                    <tr v-if="result.totalItems === 0"><td colspan="5">No hay usuarios con esos filtros.</td></tr>
                </tbody>
            </table>
        </div>

        <PaginationNav :page="result.page" :total-pages="result.totalPages" @change="page => router.push({ query: { ...route.query, page } })" />
    </main>
</template>
