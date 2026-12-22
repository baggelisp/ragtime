import { skipToken, useQuery } from '@tanstack/react-query'
import { ConversationsApi } from '@/api/ConversationsApi'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { HttpUtility } from '@/utils/HttpUtility'

const MAX_RETRIES = 2

export const useConversation = (id: string | null, viewKey: string) =>
    useQuery({
        // Each view reads its own copy: an earlier one misses what was asked since.
        queryKey: ['conversation', id, viewKey],
        queryFn: id ? () => ConversationsApi.get(id) : skipToken,
        // It only seeds the screen: never refetched while shown, never used by another view.
        staleTime: Infinity,
        gcTime: 0,
        retry: (failureCount, error) =>
            HttpUtility.decideErrorCode(error)
                !== ERROR_CODES.conversationNotFound
            && failureCount < MAX_RETRIES,
    })
