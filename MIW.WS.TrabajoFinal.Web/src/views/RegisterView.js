import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '../api'
import { login } from '../auth'
import { showNotice } from '../notice'
import AppIcon from '../components/AppIcon.vue'
import PasswordInput from '../components/PasswordInput.vue'

// La validación local evita enviar un formulario incompleto al servicio de registro.
export default {
    name: 'RegisterView',
    components: { AppIcon, PasswordInput },
    setup() {
        const router = useRouter()
        const form = reactive({ name: '', email: '', password: '', confirmPassword: '' })
        const errors = ref({})
        const error = ref('')
        const sending = ref(false)

        function validate() {
            const validationErrors = {}
            if (form.name.trim().length < 2)
                validationErrors.name = 'El nombre debe tener al menos 2 caracteres.'
            if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim()))
                validationErrors.email = 'El correo electrónico no es válido.'
            if (form.password.length < 8)
                validationErrors.password = 'La contraseña debe tener al menos 8 caracteres.'
            if (form.password !== form.confirmPassword)
                validationErrors.confirmPassword = 'Las contraseñas no coinciden.'
            errors.value = validationErrors
            return Object.keys(validationErrors).length === 0
        }

        async function submit() {
            error.value = ''
            if (!validate()) return
            sending.value = true
            try {
                await api.post('/auth/register', {
                    name: form.name.trim(),
                    email: form.email.trim(),
                    password: form.password,
                })
                await login(form.email.trim(), form.password)
                showNotice(
                    `¡Bienvenido, ${form.name.trim()}! Tu cuenta se ha creado correctamente.`,
                )
                router.push('/')
            } catch (exception) {
                if (exception.status === 409) errors.value = { email: exception.message }
                else error.value = exception.fullMessage
            } finally {
                sending.value = false
            }
        }

        return { form, errors, error, sending, submit }
    },
}
