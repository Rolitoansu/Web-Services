import { useRoute } from 'vue-router'
import AppFooter from './components/AppFooter.vue'
import AppHeader from './components/AppHeader.vue'
import { notice } from './notice'

// Los avisos de navegación se muestran en la estructura común de la aplicación.
export default {
    name: 'App',
    components: { AppFooter, AppHeader },
    setup() {
        const route = useRoute()

        return { notice, route }
    },
}
