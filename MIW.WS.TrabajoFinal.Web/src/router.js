import { createRouter, createWebHistory } from 'vue-router'
import { auth } from './auth'
import { nextPage } from './notice'

const routes = [
    {
        path: '/',
        name: 'home',
        component: () => import('./views/HomeView.vue'),
        meta: { page: 'home-page' },
    },
    {
        path: '/estaciones-de-servicio',
        name: 'stations',
        component: () => import('./views/StationsView.vue'),
        meta: { page: 'stations-page' },
    },
    {
        path: '/estaciones-de-servicio/nueva',
        name: 'station-new',
        component: () => import('./views/StationFormView.vue'),
        meta: { admin: true },
    },
    {
        path: '/estaciones-de-servicio/:id(\\d+)',
        name: 'station',
        component: () => import('./views/StationDetailView.vue'),
        props: true,
        meta: { page: 'station-detail-page' },
    },
    {
        path: '/estaciones-de-servicio/:id(\\d+)/editar',
        name: 'station-edit',
        component: () => import('./views/StationFormView.vue'),
        props: true,
        meta: { admin: true },
    },
    {
        path: '/login',
        name: 'login',
        component: () => import('./views/LoginView.vue'),
        meta: { page: 'auth-page' },
    },
    {
        path: '/registro',
        name: 'register',
        component: () => import('./views/RegisterView.vue'),
        meta: { page: 'auth-page' },
    },
    {
        path: '/perfil',
        name: 'profile',
        component: () => import('./views/ProfileView.vue'),
        meta: { page: 'auth-page', auth: true },
    },
    {
        path: '/perfil/favoritas',
        name: 'favourites',
        component: () => import('./views/FavouritesView.vue'),
        meta: { page: 'favorites-page', auth: true },
    },
    {
        path: '/admin/usuarios',
        name: 'admin-users',
        component: () => import('./views/AdminUsersView.vue'),
        meta: { admin: true },
    },
    {
        path: '/admin/municipios',
        name: 'admin-municipalities',
        component: () => import('./views/AdminMunicipalitiesView.vue'),
        meta: { admin: true },
    },
    {
        path: '/admin/logs',
        name: 'admin-logs',
        component: () => import('./views/AdminLogsView.vue'),
        meta: { admin: true },
    },
    {
        path: '/:pathMatch(.*)*',
        name: 'not-found',
        component: () => import('./views/NotFoundView.vue'),
    },
]

const router = createRouter({
    history: createWebHistory(),
    routes,
    scrollBehavior: () => ({ top: 0 }),
})

router.beforeEach((to) => {
    if ((to.meta.auth || to.meta.admin) && !auth.isAuthenticated) {
        return { name: 'login', query: { redirect: to.fullPath } }
    }
    if (to.meta.admin && !auth.isAdmin) {
        return { name: 'not-found', params: { pathMatch: to.path.substring(1).split('/') } }
    }
})

router.afterEach(nextPage)

export default router
