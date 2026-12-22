import { describe, expect, it } from 'vitest'
import { ToolStepUtility } from '@/utils/ToolStepUtility'

const step = {
    id: '1',
    name: 'summarize_document',
    status: 'finished',
    detail: 'High-risk.pdf',
} as const

describe('ToolStepUtility', () => {
    it('names the document without its extension', () => {
        expect(ToolStepUtility.decideSentence(step)).toEqual({
            key: 'steps.summarize.finished',
            detail: 'High-risk',
        })
    })

    it.each([null, ''])('does without a detail of %j', (detail) => {
        expect(ToolStepUtility.decideSentence({ ...step, detail })).toEqual({
            key: 'steps.summarize.finishedPlain',
            detail: null,
        })
    })

    it.each(['', 'read_minds', 'toString'])(
        'says little about the tool %j',
        (name) => {
            expect(ToolStepUtility.decideSentence({ ...step, name })).toEqual({
                key: 'steps.other.finished',
                detail: null,
            })
        },
    )
})
