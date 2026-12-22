import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { useState } from 'react'
import ChatPage from '@/pages/chat/ChatPage'

const App = () => {
    const [queryClient] = useState(() => new QueryClient())

    return (
        <QueryClientProvider client={queryClient}>
            <ChatPage />
        </QueryClientProvider>
    )
}

export default App
