import { describe, expect, it } from 'vitest'
import { DateUtility } from '@/utils/DateUtility'

const NOW = new Date('2026-12-22T12:00:00Z')

const format = (iso: string | null, language = 'en') =>
    DateUtility.formatRecent({ iso, now: NOW, language })

describe('DateUtility.formatRecent', () => {
    it('is absent for null, empty and unreadable dates', () => {
        expect(format(null)).toBeNull()
        expect(format('')).toBeNull()
        expect(format('soon')).toBeNull()
    })

    it('says now for no elapsed time, or a clock that runs ahead', () => {
        expect(format(NOW.toISOString())).toBe('now')
        expect(format('2026-12-22T12:00:30Z')).toBe('now')
    })

    it('is relative within a week', () => {
        expect(format('2026-12-22T11:55:00Z')).toBe('5 min. ago')
        expect(format('2026-12-22T09:00:00Z')).toBe('3 hr. ago')
        expect(format('2026-12-21T10:00:00Z')).toBe('yesterday')
        expect(format('2026-12-21T10:00:00Z', 'el')).toBe('χθες')
    })

    it('is a short date after that, with the year when it differs', () => {
        expect(format('2026-12-01T10:00:00Z')).toBe('Dec 1')
        expect(format('2025-03-05T10:00:00Z')).toBe('Mar 5, 2025')
        expect(format('2026-12-01T10:00:00Z', 'el')).toBe('1 Δεκ')
    })
})
