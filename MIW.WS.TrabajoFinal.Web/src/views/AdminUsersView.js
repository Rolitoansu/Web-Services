import { reactive, watch } from 'vue'
import { useRoute } from 'vue-router'
import { api } from '../api'
import { auth } from '../auth'
import { usePagedTable } from '../composables/usePagedTable'
import { useAdminAction } from '../composables/useAdminAction'
import { userColumns } from '../tables/adminColumns'
import DataTable from '../components/DataTable.vue'

export default {
    name: 'AdminUsersView',
    components: { DataTable },
    setup() {
        const route = useRoute()
        const table = usePagedTable('/users')
        const mutation = useAdminAction(table.load)
        const filters = reactive({ search: '', role: '' })

        watch(
            () => route.query,
            (query) => {
                filters.search = String(query.search ?? '')
                filters.role = String(query.role ?? '')
            },
            { immediate: true },
        )

        function applyFilters() {
            table.applyFilters(filters)
        }

        function toggleRole(user) {
            const role = user.role === 'Admin' ? 'User' : 'Admin'
            mutation.run(
                () => api.patch(`/users/${user.id}/role`, { role }),
                `Rol de ${user.email} actualizado.`,
            )
        }

        function removeUser(user) {
            if (!confirm(`¿Eliminar al usuario ${user.email}?`)) return
            mutation.run(() => api.delete(`/users/${user.id}`), 'Usuario eliminado.')
        }

        return {
            ...table,
            ...mutation,
            columns: userColumns,
            auth,
            filters,
            applyFilters,
            toggleRole,
            removeUser,
        }
    },
}
