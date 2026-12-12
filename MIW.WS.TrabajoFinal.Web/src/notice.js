import { reactive } from 'vue'

export const notice = reactive({ text: '', type: 'success', pending: false })

export function showNotice(text, type = 'success') {
    notice.text = text
    notice.type = type
    notice.pending = true
}

export function nextPage() {
    if (notice.pending) notice.pending = false
    else notice.text = ''
}
