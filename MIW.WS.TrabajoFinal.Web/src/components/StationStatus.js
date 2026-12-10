import { computed } from 'vue'
import { isOpen } from '../utils/schedule'

// Un horario que no se reconoce no debe mostrarse como una estación cerrada.
export default {
    name: 'StationStatus',
    props: { schedule: String, long: Boolean },
    setup(props) {
        const open = computed(() => isOpen(props.schedule))

        return { open }
    },
}
