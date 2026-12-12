import { computed } from 'vue'
import { isOpen } from '../utils/schedule'

export default {
    name: 'StationStatus',
    props: { schedule: String, long: Boolean },
    setup(props) {
        const open = computed(() => isOpen(props.schedule))

        return { open }
    },
}
