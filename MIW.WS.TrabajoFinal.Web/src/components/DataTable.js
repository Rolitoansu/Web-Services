import { computed } from 'vue'
import {
    FlexRender,
    rowPaginationFeature,
    rowSortingFeature,
    tableFeatures,
    useTable,
} from '@tanstack/vue-table'
import { PAGE_SIZES } from '../utils/pagination'
import PaginationNav from './PaginationNav.vue'

const features = tableFeatures({ rowPaginationFeature, rowSortingFeature })

export default {
    name: 'DataTable',
    components: { FlexRender, PaginationNav },
    props: {
        rows: { type: Array, required: true },
        columns: { type: Array, required: true },
        caption: { type: String, required: true },
        page: { type: Number, default: 1 },
        pageSize: { type: Number, default: 15 },
        totalItems: { type: Number, default: 0 },
        sort: { type: String, default: '' },
        loading: Boolean,
        error: String,
    },
    emits: ['change', 'retry'],
    setup(props, { emit }) {
        const pagination = computed(() => ({ pageIndex: props.page - 1, pageSize: props.pageSize }))
        const sorting = computed(() => {
            if (!props.sort) return []
            const [id, direction] = props.sort.split('-')
            return [{ id, desc: direction === 'desc' }]
        })

        function changePagination(update) {
            const next = typeof update === 'function' ? update(pagination.value) : update
            const sizeChanged = next.pageSize !== props.pageSize
            emit('change', {
                page: sizeChanged ? 1 : next.pageIndex + 1,
                pageSize: next.pageSize,
                sort: props.sort,
            })
        }

        function changeSorting(update) {
            const [column] = typeof update === 'function' ? update(sorting.value) : update
            if (!column) return
            emit('change', {
                page: 1,
                pageSize: props.pageSize,
                sort: `${column.id}-${column.desc ? 'desc' : 'asc'}`,
            })
        }

        // La API ordena y pagina el conjunto completo; TanStack gestiona los controles de la tabla.
        const table = useTable({
            features,
            data: computed(() => props.rows),
            get columns() {
                return props.columns
            },
            get rowCount() {
                return props.totalItems
            },
            state: computed(() => ({ pagination: pagination.value, sorting: sorting.value })),
            manualPagination: true,
            manualSorting: true,
            enableMultiSort: false,
            enableSortingRemoval: false,
            sortDescFirst: false,
            autoResetPageIndex: false,
            onPaginationChange: changePagination,
            onSortingChange: changeSorting,
            getRowId: (row) => String(row.id),
        })

        const range = computed(() => {
            if (!props.rows.length) return '0 registros'
            const first = (props.page - 1) * props.pageSize + 1
            const last = first + props.rows.length - 1
            return `${first}–${last} de ${props.totalItems} registros`
        })

        function changePage(page) {
            table.setPageIndex(page - 1)
        }
        function changeSize(event) {
            table.setPageSize(Number(event.target.value))
        }
        function toggleSort(column) {
            column.toggleSorting()
        }
        function ariaSort(column) {
            const direction = column.getIsSorted()
            return direction ? (direction === 'asc' ? 'ascending' : 'descending') : undefined
        }

        return { table, pageSizes: PAGE_SIZES, range, changePage, changeSize, toggleSort, ariaSort }
    },
}
