import assert from 'node:assert/strict'
import test from 'node:test'
import { createServer } from 'vite'
import vue from '@vitejs/plugin-vue'
import { createSSRApp, h, onServerPrefetch } from 'vue'
import { renderToString } from '@vue/server-renderer'
import { createMemoryHistory, createRouter } from 'vue-router'

async function createTestServer() {
    return createServer({
        configFile: false,
        server: { middlewareMode: true, hmr: false },
        plugins: [
            vue(),
            {
                name: 'station-detail-fixtures',
                enforce: 'pre',
                resolveId(source) {
                    if (/(?:^|\/)auth(?:\.js)?$/.test(source)) return '\0test-auth'
                    if (/(?:^|\/)api(?:\.js)?$/.test(source)) return '\0test-api'
                },
                load(id) {
                    if (id === '\0test-auth')
                        return `
                    export const auth = { isAuthenticated: false, isAdmin: false }
                    export function logout() {}
                `
                    if (id === '\0test-api')
                        return `
                    export const api = { async get() {
                        const error = new Error('La estación no existe.')
                        error.status = 404
                        throw error
                    } }
                `
                },
            },
        ],
    })
}

test('el identificador del contenido no sobrescribe la estación recibida desde la ruta', async () => {
    const server = await createTestServer()
    try {
        const { default: App } = await server.ssrLoadModule('/src/App.vue')
        const probe = {
            props: ['id'],
            setup: (props) => () => h('main', { id: 'contenido', 'data-station-id': props.id }),
        }
        const router = createRouter({
            history: createMemoryHistory(),
            routes: [{ path: '/estaciones-de-servicio/:id', component: probe, props: true }],
        })
        const app = createSSRApp(App).use(router)
        await router.push('/estaciones-de-servicio/42')
        const html = await renderToString(app)
        assert.match(html, /data-station-id="42"/)
        assert.doesNotMatch(html, /data-station-id="contenido"/)
        assert.match(html, /href="#contenido"/)
    } finally {
        await server.close()
    }
})

test('un fallo de la API se conserva para mostrarlo sin provocar otro error en el watcher', async () => {
    const server = await createTestServer()
    try {
        const { default: Detail } = await server.ssrLoadModule('/src/views/StationDetailView.js')
        let state
        const wrapper = {
            setup() {
                state = Detail.setup({ id: '404' })
                onServerPrefetch(async () => {
                    await Promise.resolve()
                })
                return () => h('p', state.error.value?.message)
            },
        }
        const router = createRouter({
            history: createMemoryHistory(),
            routes: [{ path: '/', component: wrapper }],
        })
        const app = createSSRApp(wrapper).use(router)
        await router.push('/')
        const html = await renderToString(app)
        assert.equal(state.error.value.status, 404)
        assert.equal(state.station.value, null)
        assert.match(html, /La estación no existe/)
    } finally {
        await server.close()
    }
})
