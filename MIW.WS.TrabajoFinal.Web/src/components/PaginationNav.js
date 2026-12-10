import { computed } from 'vue'

// Se muestran las páginas cercanas a la actual sin generar enlaces para todo el listado.
export default {
    name: 'PaginationNav',
    props: {
        page: { type: Number, required: true },
        totalPages: { type: Number, required: true },
    },
    emits: ['change'],
    setup(props, { emit }) {
        const pages = computed(() => {
            const start = Math.max(1, props.page - 2)
            const end = Math.min(props.totalPages, props.page + 2)
            return Array.from({ length: end - start + 1 }, (_, i) => start + i)
        })

        const go = (page) => {
            if (page >= 1 && page <= props.totalPages && page !== props.page) emit('change', page)
        }

        return { pages, go }
    },
}
