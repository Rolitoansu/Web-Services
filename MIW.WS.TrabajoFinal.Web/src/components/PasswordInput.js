import { computed, ref } from 'vue'
import AppIcon from './AppIcon.vue'

// La visibilidad solo afecta a este campo; el valor se comunica al formulario con v-model.
export default {
    name: 'PasswordInput',
    components: { AppIcon },
    props: {
        id: { type: String, required: true },
        placeholder: String,
        autocomplete: String,
        modelValue: { type: String, default: '' },
    },
    emits: ['update:modelValue'],
    setup(props, { emit }) {
        const model = computed({
            get: () => props.modelValue,
            set: (value) => emit('update:modelValue', value),
        })

        const visible = ref(false)

        return { model, visible }
    },
}
