import { useQuery } from '@tanstack/react-query'
import { ConversationsApi } from '@/api/ConversationsApi'

export const useConversations = () =>
    useQuery({
        queryKey: ['conversations'],
        queryFn: ({ signal }) => ConversationsApi.list(signal),
    })
