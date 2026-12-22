export type FormatRecentParams = {
    iso: string | null
    now: Date
    language: string
}

type FormatAgoParams = { elapsed: number; language: string }

const MINUTE = 60 * 1000
const HOUR = 60 * MINUTE
const DAY = 24 * HOUR
const WEEK = 7 * DAY

export class DateUtility {
    /** "5 min. ago" within a week, a short date after that. */
    static formatRecent({
        iso,
        now,
        language,
    }: FormatRecentParams): string | null {
        const date = new Date(iso ?? '')
        if (Number.isNaN(date.getTime())) return null

        const elapsed = now.getTime() - date.getTime()
        if (elapsed < WEEK) {
            return DateUtility.formatAgo({ elapsed, language })
        }

        const isSameYear = date.getFullYear() === now.getFullYear()

        return new Intl.DateTimeFormat(language, {
            day: 'numeric',
            month: 'short',
            year: isSameYear ? undefined : 'numeric',
        }).format(date)
    }

    private static formatAgo({ elapsed, language }: FormatAgoParams): string {
        const format = new Intl.RelativeTimeFormat(language, {
            numeric: 'auto',
            style: 'short',
        })

        if (elapsed < MINUTE) return format.format(0, 'second')
        if (elapsed < HOUR) {
            return format.format(-Math.floor(elapsed / MINUTE), 'minute')
        }
        if (elapsed < DAY) {
            return format.format(-Math.floor(elapsed / HOUR), 'hour')
        }

        return format.format(-Math.floor(elapsed / DAY), 'day')
    }
}
