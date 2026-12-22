import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import App from '@/App'

const PASSAGE = 'Article 99. The full passage about fines.'

const CITATION = {
    index: 1,
    documentId: 'doc-1',
    documentName: 'ai-act-penalties.pdf',
    chunkId: 'chunk-1',
    preview: 'Article 99',
}

const STREAM = [
    'event: token\ndata: {"text":"Fines reach **35 million** "}\n\n',
    'event: token\ndata: {"text":"euros [1] [4]."}\n\n',
    `event: citation\ndata: ${JSON.stringify(CITATION)}\n\n`,
    'event: done\ndata: {"conversationId":"c1","usage":{"promptTokens":1,"completionTokens":1}}\n\n',
].join('')

const respond = (url: string) => {
    if (url === '/api/chat') {
        return new Response(STREAM, {
            headers: { 'Content-Type': 'text/event-stream' },
        })
    }
    if (url === '/api/model') {
        return Response.json({
            provider: 'ollama',
            chatModel: 'llama3.2:3b',
            isReady: true,
        })
    }
    if (url === '/api/documents/doc-1/chunks/chunk-1') {
        return Response.json({
            id: 'chunk-1',
            documentId: 'doc-1',
            documentName: 'ai-act-penalties.pdf',
            index: 0,
            text: PASSAGE,
        })
    }

    return Response.json([])
}

describe('ChatPage', () => {
    afterEach(() => {
        window.history.replaceState(null, '', '/')
        vi.unstubAllGlobals()
    })

    it('offers a new question before there is any history', async () => {
        vi.stubGlobal(
            'fetch',
            vi.fn((url: string) => Promise.resolve(respond(url))),
        )
        render(<App />)

        const sidebar = screen.getByRole('complementary')
        expect(
            within(sidebar).getByRole('link', { name: 'New question' }),
        ).toBeVisible()
        expect(
            await screen.findByRole('button', { name: /How large can/ }),
        ).toBeEnabled()
        expect(screen.queryByRole('navigation')).toBeNull()
    })

    it('streams an answer and opens the passage behind a citation', async () => {
        const fetchMock =
            vi.fn<(url: string, init?: RequestInit) => Promise<Response>>()
        fetchMock.mockImplementation(async (url) => respond(url))
        vi.stubGlobal('fetch', fetchMock)
        const user = userEvent.setup()
        render(<App />)

        await user.type(
            screen.getByRole('textbox', { name: 'Your question' }),
            'How large are the fines?{Enter}',
        )

        const sources = await screen.findByRole('region', {
            name: 'Sources used',
        })
        expect(within(sources).getByText('ai-act-penalties')).toBeVisible()
        expect(screen.getByText('35 million').tagName).toBe('STRONG')
        expect(screen.queryByRole('button', { name: /source 4/i })).toBeNull()
        const chatCall = fetchMock.mock.calls.find(
            ([url]) => url === '/api/chat',
        )
        expect(chatCall?.[1]?.body).toBe(
            '{"question":"How large are the fines?","conversationId":null,"collectionIds":null,"mode":"answer"}',
        )

        await user.click(screen.getByRole('button', { name: /^Open source 1/ }))

        const dialog = await screen.findByRole('dialog')
        expect(await within(dialog).findByText(PASSAGE)).toBeVisible()
    })

    it('shows why a question was refused and offers a retry', async () => {
        vi.stubGlobal(
            'fetch',
            vi.fn(async (url: string) =>
                url === '/api/chat'
                    ? Response.json({ code: 'no_documents' }, { status: 409 })
                    : respond(url),
            ),
        )
        const user = userEvent.setup()
        render(<App />)

        await user.type(
            screen.getByRole('textbox', { name: 'Your question' }),
            'Anything?{Enter}',
        )

        expect(await screen.findByRole('alert')).toHaveTextContent(
            'no document ready',
        )
        expect(
            screen.getByRole('button', { name: 'Try again' }),
        ).toBeInTheDocument()
    })
})
