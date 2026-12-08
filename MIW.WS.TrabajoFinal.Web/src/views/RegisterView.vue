<script setup>
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api } from '../api'
import { login } from '../auth'
import { showNotice } from '../notice'
import AppIcon from '../components/AppIcon.vue'
import PasswordInput from '../components/PasswordInput.vue'

const router = useRouter()

const form = reactive({ name: '', email: '', password: '', confirmPassword: '' })
const errors = ref({})
const error = ref('')
const sending = ref(false)

function validate() {
    const e = {}
    if (form.name.trim().length < 2) e.name = 'El nombre debe tener al menos 2 caracteres.'
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim())) e.email = 'El correo electrónico no es válido.'
    if (form.password.length < 8) e.password = 'La contraseña debe tener al menos 8 caracteres.'
    if (form.password !== form.confirmPassword) e.confirmPassword = 'Las contraseñas no coinciden.'
    errors.value = e
    return Object.keys(e).length === 0
}

async function submit() {
    error.value = ''
    if (!validate()) return
    sending.value = true
    try {
        await api.post('/auth/register', { name: form.name.trim(), email: form.email.trim(), password: form.password })
        await login(form.email.trim(), form.password)
        showNotice(`¡Bienvenido, ${form.name.trim()}! Tu cuenta se ha creado correctamente.`)
        router.push('/')
    } catch (e) {
        if (e.status === 409) errors.value = { email: e.message }
        else error.value = e.fullMessage
    } finally {
        sending.value = false
    }
}
</script>

<template>
    <main>
        <div class="auth-card registration-card">
            <div class="auth-intro">
                <h1>Crea tu cuenta</h1>
                <p>Regístrate para guardar tus estaciones favoritas de Asturias</p>
            </div>

            <form class="registration-form" novalidate @submit.prevent="submit">
                <p v-if="error" class="form-error" role="alert">{{ error }}</p>

                <div class="form-field">
                    <label for="name">Nombre completo</label>
                    <div class="input-with-icon">
                        <AppIcon name="user-round" class="input-icon" />
                        <input id="name" v-model="form.name" autocomplete="name" placeholder="Ej. Juan Pérez" />
                    </div>
                    <p v-if="errors.name" class="form-error">{{ errors.name }}</p>
                </div>

                <div class="form-field">
                    <label for="email">Correo electrónico</label>
                    <div class="input-with-icon">
                        <AppIcon name="mail" class="input-icon" />
                        <input id="email" v-model="form.email" type="email" autocomplete="email" placeholder="tu@correo.com" />
                    </div>
                    <p v-if="errors.email" class="form-error">{{ errors.email }}</p>
                </div>

                <div class="password-field-pair">
                    <div class="form-field">
                        <label for="password">Contraseña</label>
                        <PasswordInput id="password" v-model="form.password" autocomplete="new-password" placeholder="Mínimo 8 caracteres" />
                    </div>
                    <div class="form-field">
                        <label for="confirmPassword">Confirmar contraseña</label>
                        <PasswordInput id="confirmPassword" v-model="form.confirmPassword" autocomplete="new-password" placeholder="Repite la contraseña" />
                    </div>
                </div>
                <p v-if="errors.password" class="form-error">{{ errors.password }}</p>
                <p v-if="errors.confirmPassword" class="form-error">{{ errors.confirmPassword }}</p>

                <div class="password-requirements">
                    <p class="section-label">La contraseña debe tener:</p>
                    <ul>
                        <li><AppIcon name="circle-check" /><span>Al menos 8 caracteres</span></li>
                    </ul>
                </div>

                <button class="button-primary" type="submit" :disabled="sending">Crear cuenta</button>
            </form>

            <p class="auth-alternative">
                <span>¿Ya tienes una cuenta?</span>
                <RouterLink to="/login">Inicia sesión aquí</RouterLink>
            </p>
        </div>
    </main>
</template>
