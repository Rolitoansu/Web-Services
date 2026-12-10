import { ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { auth, logout } from '../auth'
import AppIcon from './AppIcon.vue'
import AppNavigation from './AppNavigation.vue'

// El menú móvil se cierra al navegar, también al usar Atrás o Adelante.
export default {
    name: 'AppHeader',
    components: { AppIcon, AppNavigation },
    setup() {
        const router = useRouter()
        const route = useRoute()
        const mobileMenu = ref(null)

        watch(
            () => route.fullPath,
            () => mobileMenu.value?.hidePopover(),
        )

        function signOut() {
            logout()
            router.push('/login')
        }

        return { auth, mobileMenu, signOut }
    },
}
