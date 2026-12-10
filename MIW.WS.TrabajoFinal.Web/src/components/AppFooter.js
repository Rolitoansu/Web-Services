import AppIcon from './AppIcon.vue'

export default {
    name: 'AppFooter',
    components: { AppIcon },
    setup() {
        return { year: new Date().getFullYear() }
    },
}
