import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useState } from 'react'
import { BrowserRouter } from 'react-router'
import ChatPage from '@/pages/chat/ChatPage'

const App = () => {
    // The app and its model can run on this machine alone, so being offline must not pause a request.
    const [queryClient] = useState(
        () =>
            new QueryClient({
                defaultOptions: {
                    queries: { networkMode: 'always' },
                    mutations: { networkMode: 'always' },
                },
            }),
    )

    return (
        <QueryClientProvider client={queryClient}>
            <BrowserRouter>
                <ChatPage />
            </BrowserRouter>
        </QueryClientProvider>
    )
}

export default App
