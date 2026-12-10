import { computed, onMounted, onUnmounted, reactive, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { api, getAll } from '../api'
import { auth } from '../auth'
import { readStationFilters, stationQuery } from '../utils/stationFilters'
import AppIcon from '../components/AppIcon.vue'
import PaginationNav from '../components/PaginationNav.vue'
import StationCard from '../components/StationCard.vue'

const PAGE_SIZE = 12
const emptyResult = () => ({ items: [], page: 1, totalItems: 0, totalPages: 0 })

export default {
    name: 'StationsView',
    components: { AppIcon, PaginationNav, StationCard },
    setup() {
        const route = useRoute()
        const router = useRouter()
        const municipalities = ref([])
        const fuels = ref([])
        const result = ref(emptyResult())
        const loading = ref(false)
        const error = ref('')
        const catalogError = ref('')
        const filtersOpen = ref(false)
        const filters = reactive(readStationFilters(route.query))
        const fuelName = computed(
            () =>
                fuels.value.find(
                    (fuel) => String(fuel.id) === readStationFilters(route.query).fuelId,
                )?.name,
        )
        const hasFilters = computed(() =>
            Object.keys(stationQuery(route.query)).some((key) => key !== 'page'),
        )
        let requestId = 0

        async function load() {
            if (route.name !== 'stations') return
            Object.assign(filters, readStationFilters(route.query))
            const currentId = ++requestId
            loading.value = true
            error.value = ''
            result.value = emptyResult()
            try {
                const data = await api.get('/gas-stations', {
                    ...stationQuery(filters, route.query.page),
                    limit: PAGE_SIZE,
                })
                // Una respuesta lenta no debe sustituir los resultados de una búsqueda más reciente.
                if (currentId === requestId) result.value = data
            } catch (exception) {
                if (currentId === requestId)
                    error.value = exception.fullMessage ?? exception.message
            } finally {
                if (currentId === requestId) loading.value = false
            }
        }

        function applyFilters(page = 1) {
            const query = stationQuery(filters, page)
            if (
                JSON.stringify(query) ===
                JSON.stringify(stationQuery(route.query, route.query.page))
            )
                load()
            else router.push({ name: 'stations', query })
        }

        function submitFilters() {
            filtersOpen.value = false
            applyFilters()
        }

        function resetFilters() {
            Object.assign(filters, readStationFilters())
            applyFilters()
        }

        async function loadCatalogs() {
            catalogError.value = ''
            try {
                const [allMunicipalities, allFuels] = await Promise.all([
                    getAll('/municipalities', { sort: 'name-asc' }),
                    getAll('/fuels', { sort: 'name-asc' }),
                ])
                municipalities.value = allMunicipalities
                fuels.value = allFuels
            } catch (exception) {
                catalogError.value = exception.message
            }
        }

        onMounted(loadCatalogs)
        onUnmounted(() => requestId++)
        watch(() => route.query, load, { immediate: true })
        return {
            auth,
            municipalities,
            fuels,
            result,
            loading,
            error,
            catalogError,
            filtersOpen,
            filters,
            fuelName,
            hasFilters,
            applyFilters,
            submitFilters,
            resetFilters,
            load,
            loadCatalogs,
        }
    },
}
