<script setup>
defineProps({ name: { type: String, required: true } })
</script>

<template>
    <svg class="icon" focusable="false" width="24" height="24" viewBox="0 0 24 24" aria-hidden="true">
        <use :href="`/images/icons.svg#${name}`"></use>
    </svg>
</template>
