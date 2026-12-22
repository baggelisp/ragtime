import { describe, expect, it } from 'vitest'
import { AnswerUtility, type AnswerBlock } from '@/utils/AnswerUtility'

const describeBlocks = (blocks: AnswerBlock[]) =>
    blocks.map((block) => {
        const lines = block.type === 'list' ? block.items : block.lines
        const texts = lines.map((line) =>
            line.segments
                .map((segment) => {
                    if (segment.type === 'citations') {
                        return `{${segment.indexes.join(' ')}}`
                    }

                    return segment.isBold
                        ? `<b>${segment.text}</b>`
                        : segment.text
                })
                .join(''),
        )

        return [block.type, ...texts]
    })

const parse = (text: string, citedIndexes: number[] = []) =>
    describeBlocks(AnswerUtility.parse({ text, citedIndexes }))

describe('AnswerUtility.parse', () => {
    it('returns no blocks for empty text', () => {
        expect(parse('')).toEqual([])
        expect(parse('\n\n  ')).toEqual([])
    })

    it('splits paragraphs and keeps line breaks as lines', () => {
        expect(parse('a\nb\n\nc')).toEqual([
            ['paragraph', 'a', 'b'],
            ['paragraph', 'c'],
        ])
    })

    it('reads bulleted and numbered lists', () => {
        const blocks = AnswerUtility.parse({
            text: 'Intro:\n- a\n* b\n\n3. c\n4) d',
            citedIndexes: [],
        })

        expect(describeBlocks(blocks)).toEqual([
            ['paragraph', 'Intro:'],
            ['list', 'a', 'b'],
            ['list', 'c', 'd'],
        ])
        expect(blocks[2]).toMatchObject({ isOrdered: true, start: 3 })
    })

    it('marks bold text and drops heading marks', () => {
        expect(parse('## Fines\na **b** c')).toEqual([
            ['paragraph', 'Fines', 'a <b>b</b> c'],
        ])
    })

    it('turns markers into citations only when the citation arrived', () => {
        expect(parse('a [1] b [2][0]', [1])).toEqual([
            ['paragraph', 'a{1} b [2][0]'],
        ])
        expect(parse('a [1, 2] b [1, 3]', [1, 2])).toEqual([
            ['paragraph', 'a{1 2} b{1}[3]'],
        ])
    })

    it('keeps neighbouring markers in one group', () => {
        expect(parse('a [1][2] [3].', [1, 2, 3])).toEqual([
            ['paragraph', 'a{1 2 3}.'],
        ])
    })

    it('leaves HTML and links as text', () => {
        expect(parse('<img src=x> [a](http://b)')).toEqual([
            ['paragraph', '<img src=x> [a](http://b)'],
        ])
    })
})

describe('AnswerUtility.toPlainText', () => {
    it('handles null and empty', () => {
        expect(AnswerUtility.toPlainText(null)).toBe('')
        expect(AnswerUtility.toPlainText('')).toBe('')
    })

    it('removes markers and markdown signs', () => {
        expect(AnswerUtility.toPlainText('## A\n**b** [1, 2] c [3].')).toBe(
            'A\nb c.',
        )
    })
})
