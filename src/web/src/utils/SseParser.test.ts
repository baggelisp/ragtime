import { describe, expect, it } from 'vitest'
import { SseParser, type SseEvent } from '@/utils/SseParser'

const toStream = (chunks: Uint8Array[]) =>
    new ReadableStream<Uint8Array>({
        start(controller) {
            chunks.forEach((chunk) => controller.enqueue(chunk))
            controller.close()
        },
    })

const readAll = async (chunks: (string | Uint8Array)[]) => {
    const encoder = new TextEncoder()
    const bytes = chunks.map((chunk) =>
        typeof chunk === 'string' ? encoder.encode(chunk) : chunk,
    )
    const events: SseEvent[] = []
    for await (const event of SseParser.parse(toStream(bytes))) {
        events.push(event)
    }

    return events
}

describe('SseParser.parse', () => {
    it('yields nothing for a missing or empty stream', async () => {
        const events: SseEvent[] = []
        for await (const event of SseParser.parse(null)) events.push(event)

        expect(events).toEqual([])
        expect(await readAll([])).toEqual([])
        expect(await readAll([''])).toEqual([])
    })

    it('reads several events', async () => {
        const events = await readAll([
            'event: token\ndata: a\n\nevent: done\ndata: b\n\n',
        ])

        expect(events).toEqual([
            { event: 'token', data: 'a' },
            { event: 'done', data: 'b' },
        ])
    })

    it('joins events split across reads', async () => {
        const events = await readAll([
            'eve',
            'nt: tok',
            'en\nda',
            'ta: a\n',
            '\n',
        ])

        expect(events).toEqual([{ event: 'token', data: 'a' }])
    })

    it('joins a multi-byte character split across reads', async () => {
        const bytes = new TextEncoder().encode('data: Ω€\n\n')

        const events = await readAll([
            bytes.slice(0, 7),
            bytes.slice(7, 9),
            bytes.slice(9),
        ])

        expect(events).toEqual([{ event: 'message', data: 'Ω€' }])
    })

    it('handles CRLF, also when split between CR and LF', async () => {
        const events = await readAll([
            'event: token\r',
            '\ndata: a\r\n\r',
            '\n',
        ])

        expect(events).toEqual([{ event: 'token', data: 'a' }])
    })

    it('joins several data lines and skips comments', async () => {
        const events = await readAll([
            ': keep alive\n\ndata: a\n: note\ndata:b\n\n',
        ])

        expect(events).toEqual([{ event: 'message', data: 'a\nb' }])
    })

    it('drops an event that was cut off', async () => {
        expect(await readAll(['data: a\n\ndata: b\n'])).toEqual([
            { event: 'message', data: 'a' },
        ])
    })
})
