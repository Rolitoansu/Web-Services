import { computed, ref } from 'vue'
import { api } from '../api'
import { auth } from '../auth'
import { showNotice } from '../notice'
import AppIcon from './AppIcon.vue'

// El conjunto de favoritas mantiene sincronizadas todas las tarjetas visibles.
export default {
    name: 'FavouriteButton',
    components: { AppIcon },
    props: { stationId: { type: Number, required: true } },
    setup(props) {
        const busy = ref(false)
        const isFavourite = computed(() => auth.favouriteIds.has(props.stationId))
        const label = computed(() =>
            isFavourite.value ? 'Quitar de favoritas' : 'Añadir a favoritas',
        )

        async function toggle() {
            if (busy.value) return
            busy.value = true
            const path = `/users/favourites/gas-stations/${props.stationId}`
            try {
                if (isFavourite.value) {
                    await api.delete(path)
                    auth.favouriteIds.delete(props.stationId)
                } else {
                    await api.post(path)
                    auth.favouriteIds.add(props.stationId)
                }
            } catch (exception) {
                showNotice(exception.message, 'error')
            } finally {
                busy.value = false
            }
        }

        return { busy, isFavourite, label, toggle }
    },
}
