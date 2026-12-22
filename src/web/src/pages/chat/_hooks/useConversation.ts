import { skipToken, useQuery } from '@tanstack/react-query'
import { ConversationsApi } from '@/api/ConversationsApi'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { HttpUtility } from '@/utils/HttpUtility'

const MAX_RETRIES = 2

export const useConversation = (id: string | null) =>
    useQuery({
        queryKey: ['conversation', id],
        queryFn: id ? () => ConversationsApi.get(id) : skipToken,
        // It only seeds the screen: never refetched while shown, never reused later.
        staleTime: Infinity,
        gcTime: 0,
        retry: (failureCount, error) =>
            HttpUtility.decideErrorCode(error)
                !== ERROR_CODES.conversationNotFound
            && failureCount < MAX_RETRIES,
    })
