export type SseEvent = { event: string; data: string }

const DEFAULT_EVENT = 'message'
// A lone CR at the very end stays in the buffer: its LF may be in the next read.
const LINE_BREAK = /\r\n|\n|\r(?!$)/

export class SseParser {
    static async *parse(
        stream: ReadableStream<Uint8Array> | null,
    ): AsyncGenerator<SseEvent> {
        if (!stream) return

        const reader = stream.getReader()
        const decoder = new TextDecoder()
        let buffer = ''
        let event = DEFAULT_EVENT
        let dataLines: string[] = []

        for (;;) {
            const { done, value } = await reader.read()
            if (done) return

            buffer += decoder.decode(value, { stream: true })
            const lines = buffer.split(LINE_BREAK)
            buffer = lines.pop() ?? ''

            for (const line of lines) {
                if (line === '') {
                    if (dataLines.length > 0) {
                        yield { event, data: dataLines.join('\n') }
                    }
                    event = DEFAULT_EVENT
                    dataLines = []
                    continue
                }

                const colon = line.indexOf(':')
                const field = colon === -1 ? line : line.slice(0, colon)
                const content =
                    colon === -1 ? '' : line.slice(colon + 1).replace(/^ /, '')

                if (field === 'event') event = content
                if (field === 'data') dataLines.push(content)
            }
        }
    }
}
