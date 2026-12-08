<script setup>
import { computed, onMounted, reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import { api, getAll } from '../api'
import { showNotice } from '../notice'

const props = defineProps({ id: String })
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
    remission: 'dm'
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
            isNew.value ? null : api.get(`/gas-stations/${props.id}`)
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
                remission: (station.remission || 'dm').toLowerCase()
            })
            for (const p of station.prices) current[p.fuelId] = p.price
        }
        prices.value = fuels.map(f => ({ fuelId: f.id, fuelName: f.name, price: current[f.id] ?? '' }))
        loaded.value = true
    } catch (e) {
        error.value = e.message
    }
})

const toNumber = value => Number(String(value).replace(',', '.'))

async function save() {
    error.value = ''
    fieldErrors.value = {}

    if (!/^\d{5}$/.test(form.postalCode)) {
        fieldErrors.value.postalCode = 'El código postal debe tener 5 dígitos.'
        return
    }

    const body = {
        ...form,
        municipalityId: Number(form.municipalityId),
        latitude: toNumber(form.latitude),
        longitude: toNumber(form.longitude),
        prices: prices.value
            .filter(p => p.price !== '' && p.price !== null)
            .map(p => ({ fuelId: p.fuelId, price: toNumber(p.price) }))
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
    } catch (e) {
        error.value = e.fullMessage
    } finally {
        saving.value = false
    }
}
</script>

<template>
    <main class="page-content">
        <nav class="breadcrumbs" aria-label="Migas de pan">
            <RouterLink to="/">Inicio</RouterLink>
            <span aria-hidden="true">/</span>
            <RouterLink to="/estaciones-de-servicio">Estaciones de servicio</RouterLink>
            <span aria-hidden="true">/</span>
            <template v-if="!isNew">
                <RouterLink :to="`/estaciones-de-servicio/${id}`">{{ form.name || id }}</RouterLink>
                <span aria-hidden="true">/</span>
            </template>
            <span aria-current="page">{{ title }}</span>
        </nav>

        <div class="page-heading">
            <div>
                <h1>{{ title }}</h1>
                <p v-if="isNew">Da de alta una estación de servicio que no aparece en los datos del Ministerio.</p>
                <p v-else>Modifica los datos de la estación. Los precios que indiques se registran con fecha de hoy.</p>
            </div>
        </div>

        <p v-if="error" class="form-error" role="alert">{{ error }}</p>

        <form v-if="loaded" class="surface-card padded" novalidate @submit.prevent="save">
            <div class="form-grid">
                <div class="span-all">
                    <label for="name">Rótulo</label>
                    <input id="name" v-model="form.name" required maxlength="100" placeholder="Ej. REPSOL" />
                </div>
                <div class="span-all">
                    <label for="address">Dirección</label>
                    <input id="address" v-model="form.address" required maxlength="250" placeholder="Ej. CALLE URÍA, 1" />
                </div>
                <div>
                    <label for="locality">Localidad</label>
                    <input id="locality" v-model="form.locality" required maxlength="100" />
                </div>
                <div>
                    <label for="postalCode">Código postal</label>
                    <input id="postalCode" v-model="form.postalCode" inputmode="numeric" maxlength="5" :aria-invalid="!!fieldErrors.postalCode" />
                    <span v-if="fieldErrors.postalCode" class="form-error">{{ fieldErrors.postalCode }}</span>
                </div>
                <div>
                    <label for="municipality">Municipio</label>
                    <select id="municipality" v-model="form.municipalityId" required>
                        <option value="" disabled>Selecciona un municipio</option>
                        <option v-for="m in municipalities" :key="m.id" :value="m.id">{{ m.name }}</option>
                    </select>
                </div>
                <div>
                    <label for="latitude">Latitud</label>
                    <input id="latitude" v-model="form.latitude" inputmode="decimal" />
                </div>
                <div>
                    <label for="longitude">Longitud</label>
                    <input id="longitude" v-model="form.longitude" inputmode="decimal" />
                </div>
                <div class="span-all">
                    <label for="schedule">Horario</label>
                    <input id="schedule" v-model="form.schedule" required maxlength="250" placeholder="Ej. L-V: 06:00-22:00; S: 08:00-14:00" />
                    <small>Formato del Ministerio: «L-D: 24H», «L-V: 06:00-22:00; S: 08:00-14:00»…</small>
                </div>
                <div>
                    <label for="saleType">Tipo de venta</label>
                    <select id="saleType" v-model="form.saleType">
                        <option value="P">Venta al público</option>
                        <option value="R">Venta restringida a socios</option>
                    </select>
                </div>
                <div>
                    <label for="margin">Margen de la vía</label>
                    <select id="margin" v-model="form.margin">
                        <option value="D">Derecho</option>
                        <option value="I">Izquierdo</option>
                        <option value="N">No aplica</option>
                    </select>
                </div>
                <div>
                    <label for="remission">Remisión de datos</label>
                    <select id="remission" v-model="form.remission">
                        <option value="dm">Directa al Ministerio (DM)</option>
                        <option value="om">Otros medios (OM)</option>
                    </select>
                </div>
            </div>

            <h2>Precios (€)</h2>
            <p class="field-help">Deja en blanco los combustibles que la estación no vende.</p>
            <div class="form-grid">
                <div v-for="p in prices" :key="p.fuelId">
                    <label :for="`price-${p.fuelId}`">{{ p.fuelName }}</label>
                    <input :id="`price-${p.fuelId}`" v-model="p.price" inputmode="decimal" placeholder="—" />
                </div>
            </div>

            <div class="admin-actions form-actions">
                <button type="submit" class="button-primary" :disabled="saving">{{ isNew ? 'Crear estación' : 'Guardar cambios' }}</button>
                <RouterLink class="button" :to="isNew ? '/estaciones-de-servicio' : `/estaciones-de-servicio/${id}`">Cancelar</RouterLink>
            </div>
        </form>
    </main>
</template>
