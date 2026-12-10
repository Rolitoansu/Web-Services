import { computed, onUnmounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api } from '../api'
import { PAGE_SIZES } from '../utils/pagination'

// Los listados administrativos comparten carga, paginación y sincronización con la URL.
export function usePagedTable(endpoint, { defaultSize = 15, defaultSort = '' } = {}) {
    const route = useRoute()
    const router = useRouter()
    const routeName = route.name
    const result = ref({ items: [], page: 1, totalItems: 0, totalPages: 0 })
    const loading = ref(false)
    const error = ref('')
    const pageSize = computed(() => {
        const size = Number(route.query.limit)
        return PAGE_SIZES.includes(size) ? size : defaultSize
    })
    const sort = computed(() => String(route.query.sort ?? defaultSort))
    let requestId = 0

    async function load() {
        if (route.name !== routeName) return
        const currentId = ++requestId
        loading.value = true
        error.value = ''
        try {
            const data = await api.get(endpoint, {
                ...route.query,
                limit: pageSize.value,
                sort: sort.value || undefined,
            })
            if (requestId === currentId) {
                // Una baja puede dejar vacía la última página; se vuelve a la última que aún tiene filas.
                if (data.totalPages > 0 && data.page > data.totalPages) {
                    router.replace({ query: { ...route.query, page: data.totalPages } })
                } else {
                    result.value = data
                }
            }
        } catch (exception) {
            if (requestId === currentId) error.value = exception.fullMessage ?? exception.message
        } finally {
            if (requestId === currentId) loading.value = false
        }
    }

    function navigate(query) {
        const destination = router.resolve({ query }).fullPath
        if (destination === route.fullPath) load()
        else router.push({ query })
    }

    function applyFilters(filters) {
        const query = { limit: pageSize.value }
        if (sort.value) query.sort = sort.value
        for (const [key, value] of Object.entries(filters)) {
            const text = String(value ?? '').trim()
            if (text) query[key] = text
        }
        navigate(query)
    }

    function changeTable({ page, pageSize: size, sort: order }) {
        const query = { ...route.query, page, limit: size }
        if (order) query.sort = order
        navigate(query)
    }

    watch(() => route.query, load, { immediate: true })
    onUnmounted(() => requestId++)
    return { result, loading, error, pageSize, sort, load, applyFilters, changeTable }
}
