import { reactive, watch } from 'vue'
import { useRoute } from 'vue-router'
import { usePagedTable } from '../composables/usePagedTable'
import { logColumns } from '../tables/adminColumns'
import DataTable from '../components/DataTable.vue'

export default {
    name: 'AdminLogsView',
    components: { DataTable },
    setup() {
        const route = useRoute()
        const table = usePagedTable('/logs', { defaultSize: 25 })
        const filters = reactive({ level: '', service: '', from: '', to: '' })

        watch(
            () => route.query,
            (query) => {
                for (const key of Object.keys(filters)) filters[key] = String(query[key] ?? '')
            },
            { immediate: true },
        )

        function applyFilters() {
            table.applyFilters(filters)
        }

        return { ...table, columns: logColumns, filters, applyFilters }
    },
}
