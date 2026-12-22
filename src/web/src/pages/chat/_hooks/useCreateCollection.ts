import { useMutation, useQueryClient } from '@tanstack/react-query'
import { CollectionsApi } from '@/api/CollectionsApi'

export const useCreateCollection = () => {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (name: string) => CollectionsApi.create(name),
        onSettled: () =>
            queryClient.invalidateQueries({ queryKey: ['collections'] }),
    })
}
