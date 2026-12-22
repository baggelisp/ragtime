import { describe, expect, it } from 'vitest'
import el from './el.json'
import en from './en.json'

function listKeys(value: unknown, prefix = ''): string[] {
    if (typeof value !== 'object' || value === null) return [prefix]

    return Object.entries(value).flatMap(([key, child]) =>
        listKeys(child, `${prefix}.${key}`),
    )
}

describe('translations', () => {
    it('has the same keys in English and Greek', () => {
        expect(listKeys(el).sort()).toEqual(listKeys(en).sort())
    })
})
