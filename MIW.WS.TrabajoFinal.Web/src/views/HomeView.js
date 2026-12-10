import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '../api'
import { stationQuery } from '../utils/stationFilters'
import AppIcon from '../components/AppIcon.vue'
import StationCard from '../components/StationCard.vue'

const FEATURED_FUELS = ['GOA', 'G95E5']

export default {
    name: 'HomeView',
    components: { AppIcon, StationCard },
    setup() {
        const router = useRouter()
        const search = ref('')
        const cheapest = ref([])
        const totalStations = ref(null)
        const totalMunicipalities = ref(null)
        const loading = ref(false)
        const error = ref('')

        async function load() {
            if (loading.value) return
            loading.value = true
            error.value = ''
            try {
                const [fuels, stations, municipalities] = await Promise.all([
                    api.get('/fuels', { limit: 100 }),
                    api.get('/gas-stations', { limit: 1 }),
                    api.get('/municipalities', { limit: 1 }),
                ])
                totalStations.value = stations.totalItems
                totalMunicipalities.value = municipalities.totalItems

                // Las dos listas se cargan a la vez y mantienen siempre el mismo orden.
                const featured = FEATURED_FUELS.map((code) =>
                    fuels.items.find((fuel) => fuel.code === code),
                ).filter(Boolean)
                cheapest.value = await Promise.all(
                    featured.map(async (fuel) => {
                        const result = await api.get('/gas-stations', {
                            fuelId: fuel.id,
                            sort: 'price-asc',
                            limit: 3,
                        })
                        return { fuel, stations: result.items }
                    }),
                )
            } catch (exception) {
                error.value = exception.message
            } finally {
                loading.value = false
            }
        }

        function searchStations() {
            router.push({ name: 'stations', query: stationQuery({ search: search.value }) })
        }

        onMounted(load)
        return {
            search,
            cheapest,
            totalStations,
            totalMunicipalities,
            loading,
            error,
            load,
            searchStations,
        }
    },
}
