import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import DocumentsSection from './DocumentsSection'

const DOCUMENT = {
    id: 'u1',
    collectionId: 'c',
    name: 'notes.md',
    status: 'ready',
    failureCode: null,
    createdAt: '2026-12-22T10:00:00Z',
    isSample: false,
}

const COLLECTIONS = [
    { id: 's', name: 'EU AI Act', isSample: true, documentCount: 0 },
    { id: 'c', name: 'Contracts', isSample: false, documentCount: 1 },
]

const fetchMock =
    vi.fn<(url: string, init?: RequestInit) => Promise<Response>>()

const countCalls = (method: string) =>
    fetchMock.mock.calls.filter(([, init]) => init?.method === method).length

const renderSection = () => {
    const client = new QueryClient({
        defaultOptions: { queries: { retry: false } },
    })
    render(
        <QueryClientProvider client={client}>
            <DocumentsSection
                selection={{ excludedIds: [], toggle: vi.fn() }}
            />
        </QueryClientProvider>,
    )

    return client
}

describe('DocumentsSection', () => {
    let documents = [DOCUMENT]

    beforeEach(() => {
        documents = [DOCUMENT]
        fetchMock.mockReset()
        fetchMock.mockImplementation(async (url, init) => {
            if (url === '/api/collections') return Response.json([])
            if (init?.method === 'POST') return new Promise(() => {})
            if (init?.method === 'DELETE') {
                documents = []

                return new Response(null, { status: 204 })
            }

            return Response.json(documents)
        })
        vi.stubGlobal('fetch', fetchMock)
    })

    afterEach(() => {
        vi.unstubAllGlobals()
    })

    it('ignores a drop while an upload is running', async () => {
        const user = userEvent.setup()
        renderSection()
        const input = screen.getByLabelText(/Add your own/)
        const file = new File(['a'], 'a.md')
        await user.upload(input, file)
        const zone = await screen.findByText('Uploading 1 file')

        fireEvent.drop(zone, { dataTransfer: { files: [file] } })

        expect(countCalls('POST')).toBe(1)
        expect(zone.closest('label')).toHaveAttribute('data-disabled', 'true')
    })

    it('keeps the list when a refetch fails', async () => {
        const client = renderSection()
        await screen.findByText('notes')
        fetchMock.mockImplementation(async () =>
            Response.json({ code: 'x' }, { status: 500 }),
        )

        await act(() => client.refetchQueries())

        expect(await screen.findByRole('alert')).toBeVisible()
        expect(screen.getByText('notes')).toBeInTheDocument()
    })

    it('deletes after confirmation and moves focus to the heading', async () => {
        const user = userEvent.setup()
        renderSection()
        const remove = await screen.findByRole('button', {
            name: 'Delete notes.md',
        })

        await user.click(remove)
        await user.click(screen.getByRole('button', { name: 'Cancel' }))
        expect(screen.queryByRole('dialog')).toBeNull()
        expect(countCalls('DELETE')).toBe(0)

        await user.click(remove)
        await user.click(screen.getByRole('button', { name: 'Delete' }))

        await waitFor(() => expect(screen.queryByText('notes')).toBeNull())
        expect(countCalls('DELETE')).toBe(1)
        expect(screen.getByRole('heading', { name: 'Documents' })).toHaveFocus()
    })

    it.each([
        ['Delete notes.md', 'Delete collection Contracts'],
        ['Delete collection Contracts', 'Delete notes.md'],
    ])(
        'drops the error of "%s" once "%s" goes through',
        async (failing, passing) => {
            fetchMock.mockImplementation(async (url, init) => {
                if (init?.method === 'DELETE') {
                    const isFailing =
                        url.includes('/api/collections/')
                        === failing.includes('collection')

                    return isFailing
                        ? Response.json(
                              { code: 'document_not_found' },
                              { status: 404 },
                          )
                        : new Response(null, { status: 204 })
                }
                if (url === '/api/collections') {
                    return Response.json(COLLECTIONS)
                }

                return Response.json(documents)
            })
            const user = userEvent.setup()
            renderSection()
            const confirm = async (name: string) => {
                await user.click(await screen.findByRole('button', { name }))
                await user.click(screen.getByRole('button', { name: 'Delete' }))
            }

            await confirm(failing)
            expect(await screen.findByRole('alert')).toHaveTextContent(
                'This document no longer exists.',
            )
            await confirm(passing)

            await waitFor(() =>
                expect(screen.queryByRole('alert')).not.toBeInTheDocument(),
            )
        },
    )
})
