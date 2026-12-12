import { useRoute } from 'vue-router'
import AppFooter from './components/AppFooter.vue'
import AppHeader from './components/AppHeader.vue'
import { notice } from './notice'

export default {
    name: 'App',
    components: { AppFooter, AppHeader },
    setup() {
        const route = useRoute()

        return { notice, route }
    },
}
