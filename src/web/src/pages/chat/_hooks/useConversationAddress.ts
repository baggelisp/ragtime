import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { RouteUtility } from '@/utils/RouteUtility'

type UseConversationAddressParams = {
    routeId: string | null
    viewKey: string
}

/** Gives a new conversation its address, without starting the view over. */
export const useConversationAddress = ({
    routeId,
    viewKey,
}: UseConversationAddressParams) => {
    const navigate = useNavigate()
    const queryClient = useQueryClient()

    return (conversationId: string) => {
        void queryClient.invalidateQueries({ queryKey: ['conversations'] })
        if (conversationId === routeId) return

        void navigate(RouteUtility.toConversation(conversationId), {
            replace: true,
            state: { viewKey },
        })
    }
}
