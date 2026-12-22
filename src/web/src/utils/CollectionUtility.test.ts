import { describe, expect, it } from 'vitest'
import { CollectionUtility } from '@/utils/CollectionUtility'

const create = (id: string, isSample = false) => ({
    id,
    name: id,
    isSample,
    documentCount: 0,
})

const collections = [create('s', true), create('a'), create('b')]

const search = (excludedIds: string[]) =>
    CollectionUtility.decideSearchedIds({ collections, excludedIds })

describe('CollectionUtility.decideSearchedIds', () => {
    it('is absent while everything, or nothing known, is searched', () => {
        for (const list of [null, []]) {
            expect(
                CollectionUtility.decideSearchedIds({
                    collections: list,
                    excludedIds: ['a'],
                }),
            ).toBeNull()
        }
        // A lone collection has no checkbox, so it cannot be left out.
        expect(
            CollectionUtility.decideSearchedIds({
                collections: [create('s', true)],
                excludedIds: ['s'],
            }),
        ).toBeNull()
        expect(search([])).toBeNull()
        expect(search(['deleted-meanwhile'])).toBeNull()
    })

    it('lists what is left, down to nothing', () => {
        expect(search(['a'])).toEqual(['s', 'b'])
        expect(search(['s', 'a', 'b'])).toEqual([])
    })
})

describe('CollectionUtility.decideName', () => {
    it('translates the name the server gives the default collection', () => {
        const decide = (name: string, isSample = false) =>
            CollectionUtility.decideName({
                collection: { ...create(name, isSample), name },
                defaultName: 'Mine',
            })

        expect(decide('My documents')).toBe('Mine')
        expect(decide('My documents', true)).toBe('My documents')
        expect(decide('')).toBe('')
        expect(decide('Contracts')).toBe('Contracts')
    })
})

describe('CollectionUtility.listOwn', () => {
    it('knows the default collection', () => {
        expect(CollectionUtility.isDefault(create(''))).toBe(false)
    })

    it('leaves the samples out', () => {
        expect(CollectionUtility.listOwn(null)).toEqual([])
        expect(CollectionUtility.listOwn([])).toEqual([])
        expect(CollectionUtility.listOwn(collections)).toHaveLength(2)
    })
})

describe('CollectionUtility.decideTargetId', () => {
    it('falls back to the default unless the choice is an own collection', () => {
        const decide = (chosenId: string | null) =>
            CollectionUtility.decideTargetId({ collections, chosenId })

        expect(decide(null)).toBeNull()
        expect(decide('')).toBeNull()
        expect(decide('s')).toBeNull()
        expect(decide('gone')).toBeNull()
        expect(decide('b')).toBe('b')
    })
})
