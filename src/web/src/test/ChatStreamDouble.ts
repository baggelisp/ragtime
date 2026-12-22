/** A chat response that the test writes piece by piece. */
export class ChatStreamDouble {
    private readonly encoder = new TextEncoder()
    private controller: ReadableStreamDefaultController<Uint8Array> | null =
        null
    signal: AbortSignal | null = null

    respond(signal: AbortSignal | null): Response {
        this.signal = signal
        const stream = new ReadableStream<Uint8Array>({
            start: (controller) => {
                this.controller = controller
                // Like fetch: an abort fails the pending read.
                signal?.addEventListener('abort', () =>
                    controller.error(new DOMException('', 'AbortError')),
                )
            },
        })

        return new Response(stream)
    }

    send(event: string, payload: unknown): void {
        const frame = `event: ${event}\ndata: ${JSON.stringify(payload)}\n\n`
        this.controller?.enqueue(this.encoder.encode(frame))
    }

    close(): void {
        this.controller?.close()
    }

    breakConnection(): void {
        this.controller?.error(new TypeError('network error'))
    }
}
