import { useRouter } from 'vue-router'
import { auth, logout } from '../auth'
import AppIcon from '../components/AppIcon.vue'

// La ficha usa la sesión compartida; no necesita una segunda petición de usuario.
export default {
    name: 'ProfileView',
    components: { AppIcon },
    setup() {
        const router = useRouter()

        function signOut() {
            logout()
            router.push('/login')
        }

        return { auth, signOut }
    },
}
