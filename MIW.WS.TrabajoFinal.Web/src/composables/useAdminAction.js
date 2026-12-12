import { ref } from 'vue'

export function useAdminAction(reload) {
    const busy = ref(false)
    const message = ref(null)

    async function run(action, successMessage) {
        if (busy.value) return false
        busy.value = true
        message.value = null
        try {
            await action()
            message.value = { type: 'success', text: successMessage }
            await reload()
            return true
        } catch (exception) {
            message.value = { type: 'error', text: exception.fullMessage ?? exception.message }
            return false
        } finally {
            busy.value = false
        }
    }

    return { busy, message, run }
}
