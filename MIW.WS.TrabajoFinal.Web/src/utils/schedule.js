// Horario del Ministerio ("L-D: 24H", "L-V: 06:00-22:00; S: 08:00-14:00"...).
// Devuelve null si no se entiende el formato.
const DAYS = 'LMXJVSD'
const BLOCK =
    /([LMXJVSD](?:\s*[-,]\s*[LMXJVSD])*)\s*:\s*(24H|\d{1,2}:\d{2}\s*-\s*\d{1,2}:\d{2}(?:\s*(?:Y|,)\s*\d{1,2}:\d{2}\s*-\s*\d{1,2}:\d{2})*)/g
const RANGE = /(\d{1,2}):(\d{2})\s*-\s*(\d{1,2}):(\d{2})/g

function parseDays(text) {
    const days = new Set()
    for (const part of text.replace(/\s/g, '').split(',')) {
        const [from, to = from] = part.split('-')
        let i = DAYS.indexOf(from)
        const end = DAYS.indexOf(to)
        if (i < 0 || end < 0) return null
        while (true) {
            days.add(i)
            if (i === end) break
            i = (i + 1) % 7
        }
    }
    return days
}

export function isOpen(schedule, now = new Date()) {
    if (!schedule) return null
    const blocks = [...schedule.toUpperCase().matchAll(BLOCK)]
    if (blocks.length === 0) return null

    const today = (now.getDay() + 6) % 7 // lunes = 0
    const minutes = now.getHours() * 60 + now.getMinutes()

    for (const [, daysText, ranges] of blocks) {
        if (!parseDays(daysText)?.has(today)) continue
        if (ranges.startsWith('24H')) return true

        for (const [, h1, m1, h2, m2] of ranges.matchAll(RANGE)) {
            const start = +h1 * 60 + +m1
            const end = +h2 * 60 + +m2
            const open =
                end > start
                    ? minutes >= start && minutes <= end
                    : minutes >= start || minutes <= end
            if (open) return true
        }
    }
    return false
}
