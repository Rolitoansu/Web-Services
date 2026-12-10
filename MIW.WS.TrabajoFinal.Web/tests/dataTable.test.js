import assert from 'node:assert/strict'
import test from 'node:test'
import { createServer } from 'vite'
import { createSSRApp, effectScope, h, nextTick, reactive } from 'vue'
import { renderToString } from '@vue/server-renderer'

test('la tabla delega página, tamaño y orden sin ordenar solo las filas cargadas', async () => {
    const server = await createServer({
        server: { middlewareMode: true, hmr: false },
        appType: 'custom',
    })
    const scope = effectScope()
    try {
        const { default: DataTable } = await server.ssrLoadModule('/src/components/DataTable.js')
        const events = []
        const props = reactive({
            rows: [
                { id: 11, name: 'Oviedo' },
                { id: 12, name: 'Avilés' },
            ],
            columns: [{ accessorKey: 'name', header: 'Nombre', enableSorting: true }],
            caption: 'Municipios',
            page: 2,
            pageSize: 10,
            totalItems: 42,
            sort: 'name-asc',
        })
        const controller = scope.run(() =>
            DataTable.setup(props, {
                emit: (name, value) => events.push({ name, value }),
            }),
        )

        assert.equal(controller.table.getPageCount(), 5)
        assert.deepEqual(
            controller.table.getRowModel().rows.map((row) => row.original.name),
            ['Oviedo', 'Avilés'],
        )
        controller.changePage(3)
        assert.deepEqual(events.pop(), {
            name: 'change',
            value: { page: 3, pageSize: 10, sort: 'name-asc' },
        })
        controller.changeSize({ target: { value: '25' } })
        assert.deepEqual(events.pop(), {
            name: 'change',
            value: { page: 1, pageSize: 25, sort: 'name-asc' },
        })
        controller.toggleSort(controller.table.getColumn('name'))
        assert.deepEqual(events.pop(), {
            name: 'change',
            value: { page: 1, pageSize: 10, sort: 'name-desc' },
        })

        props.page = 1
        props.pageSize = 25
        props.rows = [{ id: 3, name: 'Gijón' }]
        await nextTick()
        assert.equal(controller.table.getPageCount(), 2)
        assert.equal(controller.range.value, '1–1 de 42 registros')
        assert.equal(controller.table.getRowModel().rows[0].original.name, 'Gijón')
    } finally {
        scope.stop()
        await server.close()
    }
})

test('la plantilla conserva cabeceras, celdas editables y acciones de cada pantalla', async () => {
    const server = await createServer({
        server: { middlewareMode: true, hmr: false },
        appType: 'custom',
    })
    try {
        const { default: DataTable } = await server.ssrLoadModule('/src/components/DataTable.vue')
        const app = createSSRApp({
            render: () =>
                h(
                    DataTable,
                    {
                        rows: [{ id: 1, name: 'Oviedo' }],
                        columns: [
                            { accessorKey: 'name', header: 'Nombre', enableSorting: true },
                            { id: 'actions', header: 'Acciones', enableSorting: false },
                        ],
                        caption: 'Municipios editables',
                        page: 1,
                        pageSize: 15,
                        totalItems: 1,
                        sort: 'name-asc',
                    },
                    {
                        name: ({ row }) =>
                            h('input', { value: row.name, 'aria-label': 'Editar municipio' }),
                        actions: () => h('button', { type: 'button' }, 'Guardar'),
                    },
                ),
        })
        const html = await renderToString(app)
        assert.match(html, /Municipios editables/)
        assert.match(html, /Nombre/)
        assert.match(html, /aria-sort="ascending"/)
        assert.match(html, /value="Oviedo"/)
        assert.match(html, /Guardar/)
        assert.match(html, /Filas por página/)
    } finally {
        await server.close()
    }
})
