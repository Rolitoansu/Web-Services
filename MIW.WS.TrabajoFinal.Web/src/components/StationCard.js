import { auth } from '../auth'
import { formatPrice } from '../utils/format'
import AppIcon from './AppIcon.vue'
import FavouriteButton from './FavouriteButton.vue'
import StationStatus from './StationStatus.vue'

// Una sola tarjeta sirve para portada, resultados y estaciones favoritas.
export default {
    name: 'StationCard',
    components: { AppIcon, FavouriteButton, StationStatus },
    props: {
        station: { type: Object, required: true },
        fuelName: String,
    },
    setup() {
        return { auth, formatPrice }
    },
}
