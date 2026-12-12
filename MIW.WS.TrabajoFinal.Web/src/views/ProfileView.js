import { useRouter } from 'vue-router'
import { auth, logout } from '../auth'
import AppIcon from '../components/AppIcon.vue'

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
