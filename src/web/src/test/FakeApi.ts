import { ChatStreamDouble } from '@/test/ChatStreamDouble'

export type StoredConversation = {
    id: string
    title: string
    updatedAt: string
    exchanges: {
        id: string
        question: string
        answer: string
        citations: unknown[]
    }[]
}

/** Answers like the API, from what the test puts in it. */
export class FakeApi {
    conversations: StoredConversation[] = []
    streams: ChatStreamDouble[] = []
    requests: { method: string; url: string; body: unknown }[] = []

    fetch = async (url: string, init?: RequestInit): Promise<Response> => {
        const method = init?.method ?? 'GET'
        this.requests.push({ method, url, body: init?.body ?? null })

        if (url === '/api/chat') {
            const stream = new ChatStreamDouble()
            this.streams.push(stream)

            return stream.respond(init?.signal ?? null)
        }
        if (url === '/api/conversations') {
            return Response.json(this.conversations)
        }
        if (url.startsWith('/api/conversations/')) {
            return this.handleConversation(url, method)
        }
        if (url.includes('/chunks/')) {
            return Response.json({ code: 'passage_not_found' }, { status: 404 })
        }

        return Response.json([])
    }

    count(url: string): number {
        return this.requests.filter((request) => request.url === url).length
    }

    private handleConversation(url: string, method: string): Response {
        const id = url.split('/').at(-1)
        const found = this.conversations.find((item) => item.id === id)
        if (!found) {
            return Response.json(
                { code: 'conversation_not_found' },
                { status: 404 },
            )
        }
        if (method !== 'DELETE') return Response.json(found)

        this.conversations = this.conversations.filter((item) => item !== found)

        return new Response(null, { status: 204 })
    }
}
