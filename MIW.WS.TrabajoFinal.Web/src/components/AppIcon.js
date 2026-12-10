// Los iconos comparten un sprite SVG local para evitar peticiones a servicios externos.
export default {
    name: 'AppIcon',
    props: { name: { type: String, required: true } },
}
