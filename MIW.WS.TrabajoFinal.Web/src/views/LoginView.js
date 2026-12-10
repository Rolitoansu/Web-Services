import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { login } from '../auth'
import AppIcon from '../components/AppIcon.vue'
import PasswordInput from '../components/PasswordInput.vue'

// Al iniciar sesión se recupera la ruta que el usuario quería visitar.
export default {
    name: 'LoginView',
    components: { AppIcon, PasswordInput },
    setup() {
        const route = useRoute()
        const router = useRouter()
        const form = reactive({ email: '', password: '' })
        const error = ref('')
        const sending = ref(false)

        async function submit() {
            error.value = ''
            if (!form.email || !form.password) {
                error.value = 'Introduce tu correo electrónico y tu contraseña.'
                return
            }
            sending.value = true
            try {
                await login(form.email.trim(), form.password)
                const redirect = route.query.redirect
                router.push(
                    typeof redirect === 'string' && redirect.startsWith('/') ? redirect : '/',
                )
            } catch (exception) {
                error.value =
                    exception.status === 401
                        ? 'Correo o contraseña incorrectos.'
                        : exception.message
            } finally {
                sending.value = false
            }
        }

        return { route, form, error, sending, submit }
    },
}
