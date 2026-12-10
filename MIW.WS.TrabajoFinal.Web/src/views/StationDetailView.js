import { computed, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '../api'
import { auth } from '../auth'
import { showNotice } from '../notice'
import {
    formatDate,
    formatDateTime,
    formatPrice,
    marginLabel,
    remissionLabel,
    saleTypeLabel,
} from '../utils/format'
import AppIcon from '../components/AppIcon.vue'
import ErrorPage from '../components/ErrorPage.vue'
import FavouriteButton from '../components/FavouriteButton.vue'
import StationStatus from '../components/StationStatus.vue'

// El detalle vuelve a cargarse si cambia el identificador de la ruta.
export default {
    name: 'StationDetailView',
    inheritAttrs: false,
    components: { AppIcon, ErrorPage, FavouriteButton, StationStatus },
    props: { id: { type: String, required: true } },
    setup(props) {
        const router = useRouter()
        const station = ref(null)
        const error = ref(null)
        let requestId = 0
        const coordinates = computed(
            () => station.value && `${station.value.latitude},${station.value.longitude}`,
        )

        watch(
            () => props.id,
            async (id) => {
                const currentId = ++requestId
                station.value = null
                error.value = null
                try {
                    const data = await api.get(`/gas-stations/${id}`)
                    if (currentId === requestId) station.value = data
                } catch (exception) {
                    if (currentId === requestId) error.value = exception
                }
            },
            { immediate: true },
        )
        onUnmounted(() => requestId++)

        async function remove() {
            if (
                !confirm(
                    `¿Eliminar la estación «${station.value.name}» y todo su histórico de precios?`,
                )
            )
                return
            try {
                await api.delete(`/gas-stations/${props.id}`)
                auth.favouriteIds.delete(Number(props.id))
                showNotice('Estación eliminada.')
                router.push('/estaciones-de-servicio')
            } catch (exception) {
                showNotice(exception.message, 'error')
            }
        }

        return {
            auth,
            formatDate,
            formatDateTime,
            formatPrice,
            marginLabel,
            remissionLabel,
            saleTypeLabel,
            station,
            error,
            coordinates,
            remove,
        }
    },
}
