import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, getAll } from '../api'
import { showNotice } from '../notice'

export default {
    name: 'StationFormView',
    props: { id: String },
    setup(props) {
        const router = useRouter()
        const isNew = computed(() => !props.id)
        const title = computed(() => (isNew.value ? 'Nueva estación' : 'Editar estación'))
        const form = reactive({
            name: '',
            address: '',
            locality: '',
            postalCode: '',
            municipalityId: '',
            latitude: 43.36,
            longitude: -5.85,
            schedule: 'L-D: 24H',
            saleType: 'P',
            margin: 'N',
            remission: 'dm',
        })

        const prices = ref([])
        const municipalities = ref([])
        const loaded = ref(false)
        const saving = ref(false)
        const error = ref('')
        const fieldErrors = ref({})

        onMounted(async () => {
            try {
                const [allMunicipalities, fuels, station] = await Promise.all([
                    getAll('/municipalities', { sort: 'name-asc' }),
                    getAll('/fuels', { sort: 'name-asc' }),
                    isNew.value ? null : api.get(`/gas-stations/${props.id}`),
                ])
                municipalities.value = allMunicipalities

                const current = {}
                if (station) {
                    Object.assign(form, {
                        name: station.name,
                        address: station.address,
                        locality: station.locality,
                        postalCode: station.postalCode,
                        municipalityId: station.municipality.id,
                        latitude: station.latitude,
                        longitude: station.longitude,
                        schedule: station.schedule,
                        saleType: station.saleType || 'P',
                        margin: station.margin || 'N',
                        remission: (station.remission || 'dm').toLowerCase(),
                    })
                    for (const price of station.prices) current[price.fuelId] = price.price
                }
                prices.value = fuels.map((fuel) => ({
                    fuelId: fuel.id,
                    fuelName: fuel.name,
                    price: current[fuel.id] ?? '',
                }))
                loaded.value = true
            } catch (exception) {
                error.value = exception.message
            }
        })

        const toNumber = (value) => Number(String(value).replace(',', '.'))

        async function save() {
            error.value = ''
            fieldErrors.value = {}

            if (!/^\d{5}$/.test(form.postalCode)) {
                fieldErrors.value.postalCode = 'El código postal debe tener 5 dígitos.'
                return
            }

            for (const key of ['latitude', 'longitude']) {
                if (String(form[key]).trim() === '' || Number.isNaN(toNumber(form[key]))) {
                    error.value = 'Indica la latitud y la longitud de la estación.'
                    return
                }
            }

            const body = {
                ...form,
                municipalityId: Number(form.municipalityId),
                latitude: toNumber(form.latitude),
                longitude: toNumber(form.longitude),
                prices: prices.value
                    .filter((price) => price.price !== '' && price.price !== null)
                    .map((price) => ({ fuelId: price.fuelId, price: toNumber(price.price) })),
            }

            saving.value = true
            try {
                if (isNew.value) {
                    const created = await api.post('/gas-stations', body)
                    showNotice('Estación creada correctamente.')
                    router.push(`/estaciones-de-servicio/${created.id}`)
                } else {
                    await api.put(`/gas-stations/${props.id}`, body)
                    showNotice('Estación actualizada correctamente.')
                    router.push(`/estaciones-de-servicio/${props.id}`)
                }
            } catch (exception) {
                error.value = exception.fullMessage
            } finally {
                saving.value = false
            }
        }

        return {
            isNew,
            title,
            form,
            prices,
            municipalities,
            loaded,
            saving,
            error,
            fieldErrors,
            save,
        }
    },
}
