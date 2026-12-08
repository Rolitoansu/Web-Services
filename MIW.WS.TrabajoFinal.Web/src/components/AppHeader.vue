<script setup>
import { useRouter } from 'vue-router'
import { auth, logout } from '../auth'
import AppIcon from './AppIcon.vue'
import AppNavigation from './AppNavigation.vue'

const router = useRouter()

function signOut() {
    logout()
    router.push('/login')
}
</script>

<template>
    <header class="site-header">
        <RouterLink class="site-brand" to="/">
            <img src="/images/Logo_comprimido.png" alt="" />
            <span>Gasolineras de Asturias</span>
        </RouterLink>

        <button class="menu-toggle" type="button" popovertarget="mobileMenu" aria-controls="mobileMenu">
            <AppIcon name="menu" />
            <span class="visually-hidden">Menú</span>
        </button>

        <div class="site-header-content">
            <nav class="primary-navigation" aria-label="Navegación principal">
                <AppNavigation />
            </nav>
            <div class="header-actions">
                <div v-if="auth.isAuthenticated" class="header-identity">
                    <button type="button" @click="router.push('/perfil')">{{ auth.user.name }}</button>
                    <button type="button" @click="signOut">Cerrar sesión</button>
                </div>
                <template v-else>
                    <RouterLink class="button" to="/registro">Registrarse</RouterLink>
                    <RouterLink class="button button-primary" to="/login">Iniciar sesión</RouterLink>
                </template>
            </div>
        </div>

        <div id="mobileMenu" class="mobile-menu" popover="auto">
            <nav aria-label="Navegación principal">
                <AppNavigation />
            </nav>
            <div class="mobile-actions">
                <template v-if="auth.isAuthenticated">
                    <button type="button" @click="router.push('/perfil')">Mi perfil</button>
                    <button type="button" @click="signOut">Cerrar sesión</button>
                </template>
                <template v-else>
                    <RouterLink class="button" to="/registro">Registrarse</RouterLink>
                    <RouterLink class="button button-primary" to="/login">Iniciar sesión</RouterLink>
                </template>
            </div>
        </div>
    </header>
</template>
