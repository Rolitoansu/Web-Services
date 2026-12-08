<script setup>
import { ref } from 'vue'
import AppIcon from './AppIcon.vue'

defineProps({ id: { type: String, required: true }, placeholder: String, autocomplete: String })
const model = defineModel({ type: String, default: '' })
const visible = ref(false)
</script>

<template>
    <div class="input-with-icon">
        <AppIcon name="lock" class="input-icon" />
        <input :id="id" v-model="model" :type="visible ? 'text' : 'password'" :placeholder="placeholder" :autocomplete="autocomplete" />
        <button type="button" class="password-toggle" :aria-controls="id"
                :aria-label="visible ? 'Ocultar contraseña' : 'Mostrar contraseña'" @click="visible = !visible">
            <AppIcon :name="visible ? 'eye-off' : 'eye'" />
        </button>
    </div>
</template>
