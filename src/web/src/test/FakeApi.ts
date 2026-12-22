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

export type StoredCollection = {
    id: string
    name: string
    isSample: boolean
    documentCount: number
}

/** Answers like the API, from what the test puts in it. */
export class FakeApi {
    conversations: StoredConversation[] = []
    streams: ChatStreamDouble[] = []
    collections: StoredCollection[] = []
    documents: unknown[] = []
    /** A problem code that refuses the next new collection. */
    refusal: string | null = null
    /** A problem code that refuses the next agent question. */
    chatRefusal: string | null = null
    requests: { method: string; url: string; body: unknown }[] = []

    fetch = async (url: string, init?: RequestInit): Promise<Response> => {
        const method = init?.method ?? 'GET'
        this.requests.push({ method, url, body: init?.body ?? null })

        if (url === '/api/chat') {
            const isAgent = String(init?.body).includes('"mode":"agent"')
            if (this.chatRefusal && isAgent) {
                return Response.json(
                    { code: this.chatRefusal },
                    {
                        status:
                            this.chatRefusal === 'agent_rate_limited'
                                ? 429
                                : 409,
                    },
                )
            }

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

        if (url === '/api/collections' && method === 'POST') {
            return this.createCollection(init?.body)
        }
        if (url === '/api/collections') {
            return Response.json(this.collections)
        }
        if (url.startsWith('/api/collections/')) {
            this.collections = this.collections.filter(
                (item) => !url.endsWith(`/${item.id}`),
            )

            return new Response(null, { status: 204 })
        }
        if (url === '/api/documents' && method === 'POST') {
            return Response.json({ code: 'file_empty' }, { status: 400 })
        }
        if (url === '/api/documents') return Response.json(this.documents)

        return Response.json([])
    }

    private createCollection(body: unknown): Response {
        if (this.refusal) {
            return Response.json({ code: this.refusal }, { status: 409 })
        }

        const { name } = JSON.parse(String(body))
        const created = {
            id: name,
            name,
            isSample: false,
            documentCount: 0,
        }
        this.collections = [...this.collections, created]

        return Response.json(created, { status: 201 })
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
