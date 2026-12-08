<script setup>
import { useRouter } from 'vue-router'
import { auth, logout } from '../auth'
import AppIcon from '../components/AppIcon.vue'

const router = useRouter()

function signOut() {
    logout()
    router.push('/login')
}
</script>

<template>
    <main>
        <div class="auth-layout">
            <div class="auth-card">
                <div class="auth-intro">
                    <h1>Hola, {{ auth.user.name }}</h1>
                    <p>Estos son los datos de tu cuenta.</p>
                </div>

                <dl class="profile-list">
                    <div><dt>Nombre</dt><dd>{{ auth.user.name }}</dd></div>
                    <div><dt>Correo electrónico</dt><dd>{{ auth.user.email }}</dd></div>
                    <div>
                        <dt>Rol</dt>
                        <dd><span class="badge" :class="{ 'badge-admin': auth.isAdmin }">{{ auth.isAdmin ? 'Administrador' : 'Usuario' }}</span></dd>
                    </div>
                    <div><dt>Estaciones favoritas</dt><dd>{{ auth.favouriteIds.size }}</dd></div>
                </dl>

                <RouterLink class="button button-primary" to="/perfil/favoritas"><AppIcon name="heart" /> Ver mis favoritas</RouterLink>
                <div v-if="auth.isAdmin" class="admin-actions">
                    <RouterLink class="button" to="/admin/usuarios"><AppIcon name="user-round" /> Gestionar usuarios</RouterLink>
                    <RouterLink class="button" to="/admin/municipios"><AppIcon name="map" /> Gestionar municipios</RouterLink>
                    <RouterLink class="button" to="/estaciones-de-servicio/nueva"><AppIcon name="fuel-pump" /> Nueva estación</RouterLink>
                </div>
                <button type="button" @click="signOut"><AppIcon name="log-out" /> Cerrar sesión</button>
            </div>
        </div>
    </main>
</template>
