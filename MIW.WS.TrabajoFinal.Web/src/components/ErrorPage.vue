<script setup>
defineProps({
    code: [Number, String],
    title: String,
    description: String
})
</script>

<template>
    <div class="error-page">
        <main>
            <section class="error-card">
                <p class="error-code" aria-hidden="true">{{ code }}</p>
                <h1>{{ title }}</h1>
                <p>{{ description }}</p>
                <nav class="error-navigation" aria-label="Navegación de error">
                    <RouterLink class="button button-primary" to="/">Volver al inicio</RouterLink>
                    <RouterLink class="button" to="/estaciones-de-servicio">Estaciones de servicio</RouterLink>
                </nav>
            </section>
        </main>
    </div>
</template>
