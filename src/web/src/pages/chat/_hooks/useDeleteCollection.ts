import { useMutation, useQueryClient } from '@tanstack/react-query'
import { CollectionsApi } from '@/api/CollectionsApi'

export const useDeleteCollection = () => {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (id: string) => CollectionsApi.remove(id),
        onSettled: () =>
            Promise.all([
                queryClient.invalidateQueries({ queryKey: ['documents'] }),
                queryClient.invalidateQueries({ queryKey: ['collections'] }),
            ]),
    })
}
