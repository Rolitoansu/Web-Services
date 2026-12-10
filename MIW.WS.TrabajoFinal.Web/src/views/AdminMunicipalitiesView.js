import { ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { api } from '../api'
import { usePagedTable } from '../composables/usePagedTable'
import { useAdminAction } from '../composables/useAdminAction'
import { municipalityColumns } from '../tables/adminColumns'
import DataTable from '../components/DataTable.vue'

export default {
    name: 'AdminMunicipalitiesView',
    components: { DataTable },
    setup() {
        const route = useRoute()
        const table = usePagedTable('/municipalities', { defaultSort: 'name-asc' })
        const mutation = useAdminAction(table.load)
        const search = ref('')
        const newName = ref('')
        const names = ref({})

        watch(
            () => route.query.search,
            (value) => {
                search.value = String(value ?? '')
            },
            { immediate: true },
        )

        // La edición no modifica los datos originales hasta que el servicio confirma el cambio.
        watch(table.result, (result) => {
            names.value = Object.fromEntries(result.items.map((item) => [item.id, item.name]))
        })

        function applyFilters() {
            table.applyFilters({ search: search.value })
        }

        async function create() {
            const name = newName.value.trim()
            if (!name) return
            const created = await mutation.run(
                () => api.post('/municipalities', { name }),
                `Municipio «${name}» creado.`,
            )
            if (created) newName.value = ''
        }

        function rename(municipality) {
            const name = names.value[municipality.id].trim()
            if (!name) return
            mutation.run(
                () => api.patch(`/municipalities/${municipality.id}`, { name }),
                'Municipio actualizado.',
            )
        }

        function remove(municipality) {
            if (!confirm(`¿Eliminar el municipio ${municipality.name}?`)) return
            mutation.run(
                () => api.delete(`/municipalities/${municipality.id}`),
                'Municipio eliminado.',
            )
        }

        return {
            ...table,
            ...mutation,
            columns: municipalityColumns,
            search,
            newName,
            names,
            applyFilters,
            create,
            rename,
            remove,
        }
    },
}
