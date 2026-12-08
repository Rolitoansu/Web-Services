<script setup>
import { useRoute } from 'vue-router'
import AppFooter from './components/AppFooter.vue'
import AppHeader from './components/AppHeader.vue'
import { notice } from './notice'

const route = useRoute()
</script>

<template>
    <div class="app-shell" :class="route.meta.page">
        <AppHeader />
        <div v-if="notice.text" class="flash">
            <p :class="notice.type === 'error' ? 'form-error' : 'form-success'" role="status">{{ notice.text }}</p>
        </div>
        <RouterView />
        <AppFooter />
    </div>
</template>
