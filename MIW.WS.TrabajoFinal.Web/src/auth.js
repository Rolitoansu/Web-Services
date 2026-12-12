import { reactive } from 'vue'
import { api, getAll, getToken, setToken, setUnauthorizedHandler } from './api'
import router from './router'

export const auth = reactive({
    user: null,
    favouriteIds: new Set(),
    get isAuthenticated() {
        return this.user !== null
    },
    get isAdmin() {
        return this.user?.role === 'Admin'
    },
})

async function loadUser() {
    auth.user = await api.get('/users/me')
    const favourites = await getAll('/users/favourites/gas-stations')
    auth.favouriteIds = new Set(favourites.map((f) => f.gasStation.id))
}

export async function loadSession() {
    if (!getToken()) return
    try {
        await loadUser()
    } catch (exception) {
        if (exception.status === 401) logout()
    }
}

export async function login(email, password) {
    const result = await api.post('/auth/login', { email, password })
    setToken(result.accessToken)
    await loadUser()
}

export function logout() {
    setToken(null)
    auth.user = null
    auth.favouriteIds = new Set()
}

setUnauthorizedHandler(() => {
    logout()
    const current = router.currentRoute.value
    if (current.name !== 'login')
        router.push({ name: 'login', query: { expired: 1, redirect: current.fullPath } })
})
