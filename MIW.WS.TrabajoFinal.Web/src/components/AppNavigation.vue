<script setup>
import { auth } from '../auth'
</script>

<template>
    <RouterLink class="nav-link" active-class="" exact-active-class="is-current" to="/">Inicio</RouterLink>
    <RouterLink class="nav-link" active-class="is-current" to="/estaciones-de-servicio">Estaciones de servicio</RouterLink>
    <RouterLink v-if="auth.isAuthenticated" class="nav-link" active-class="is-current" to="/perfil/favoritas">Estaciones favoritas</RouterLink>
    <template v-if="auth.isAdmin">
        <RouterLink class="nav-link" active-class="is-current" to="/admin/usuarios">Usuarios</RouterLink>
        <RouterLink class="nav-link" active-class="is-current" to="/admin/municipios">Municipios</RouterLink>
        <RouterLink class="nav-link" active-class="is-current" to="/admin/logs">Logs</RouterLink>
    </template>
</template>
