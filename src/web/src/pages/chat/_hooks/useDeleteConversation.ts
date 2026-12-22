import { useMutation, useQueryClient } from '@tanstack/react-query'
import { ConversationsApi } from '@/api/ConversationsApi'

export const useDeleteConversation = (onDeleted: (id: string) => void) => {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (id: string) => ConversationsApi.remove(id),
        onSuccess: (_result, id) => onDeleted(id),
        onSettled: () =>
            queryClient.invalidateQueries({ queryKey: ['conversations'] }),
    })
}
