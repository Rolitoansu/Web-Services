import { computed, ref, watch } from 'vue'
import { auth } from '../auth'
import { usePagedTable } from '../composables/usePagedTable'
import AppIcon from '../components/AppIcon.vue'
import PaginationNav from '../components/PaginationNav.vue'
import StationCard from '../components/StationCard.vue'

export default {
    name: 'FavouritesView',
    components: { AppIcon, PaginationNav, StationCard },
    setup() {
        const table = usePagedTable('/users/favourites/gas-stations', {
            defaultSize: 12,
            defaultSort: 'name-asc',
        })
        const sort = ref(table.sort.value)
        const visible = computed(() =>
            table.result.value.items.filter((favourite) =>
                auth.favouriteIds.has(favourite.gasStation.id),
            ),
        )

        watch(table.sort, (value) => {
            sort.value = value
        })
        // Al quitar una favorita también se actualizan el total y los huecos de la página.
        watch(() => auth.favouriteIds.size, table.load)

        function changeSort() {
            table.applyFilters({ sort: sort.value })
        }

        function changePage(page) {
            table.changeTable({ page, pageSize: 12, sort: sort.value })
        }

        return { ...table, sort, visible, changeSort, changePage }
    },
}
