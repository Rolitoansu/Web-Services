import { auth } from '../auth'

// Los enlaces disponibles dependen de la sesión y del rol del usuario.
export default {
    name: 'AppNavigation',
    setup() {
        return { auth }
    },
}
