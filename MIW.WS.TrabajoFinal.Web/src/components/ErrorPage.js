// La misma pantalla resuelve recursos inexistentes y errores de carga.
export default {
    name: 'ErrorPage',
    props: {
        code: [Number, String],
        title: String,
        description: String,
    },
}
