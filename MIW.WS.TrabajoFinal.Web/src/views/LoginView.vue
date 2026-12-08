<script setup>
import { reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { login } from '../auth'
import AppIcon from '../components/AppIcon.vue'
import PasswordInput from '../components/PasswordInput.vue'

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
        router.push(typeof redirect === 'string' && redirect.startsWith('/') ? redirect : '/')
    } catch (e) {
        error.value = e.status === 401 ? 'Correo o contraseña incorrectos.' : e.message
    } finally {
        sending.value = false
    }
}
</script>

<template>
    <main>
        <div class="auth-layout">
            <div class="auth-card">
                <div class="auth-intro">
                    <h1>Bienvenido de nuevo</h1>
                    <p>Inicia sesión para gestionar tus estaciones favoritas</p>
                </div>

                <div v-if="route.query.expired" class="form-info">
                    <AppIcon name="info" />
                    <p>Tu sesión ha caducado. Vuelve a iniciar sesión para continuar.</p>
                </div>

                <form novalidate @submit.prevent="submit">
                    <p v-if="error" class="form-error" role="alert">{{ error }}</p>
                    <div>
                        <label for="email">Correo electrónico</label>
                        <div class="input-with-icon">
                            <AppIcon name="mail" class="input-icon" />
                            <input id="email" v-model="form.email" type="email" autocomplete="email" placeholder="tu@correo.com" />
                        </div>
                    </div>
                    <div>
                        <label for="password">Contraseña</label>
                        <PasswordInput id="password" v-model="form.password" autocomplete="current-password" placeholder="Tu contraseña" />
                    </div>
                    <button class="button-primary" type="submit" :disabled="sending">Iniciar sesión</button>
                </form>

                <p class="auth-alternative">
                    <span>¿No tienes cuenta?</span>
                    <RouterLink to="/registro">Regístrate aquí</RouterLink>
                </p>
            </div>
        </div>
    </main>
</template>
