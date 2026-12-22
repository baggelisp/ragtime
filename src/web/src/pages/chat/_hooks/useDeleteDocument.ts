import { useMutation, useQueryClient } from '@tanstack/react-query'
import { DocumentsApi } from '@/api/DocumentsApi'

export const useDeleteDocument = () => {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (id: string) => DocumentsApi.remove(id),
        onSettled: () =>
            Promise.all([
                queryClient.invalidateQueries({ queryKey: ['documents'] }),
                queryClient.invalidateQueries({ queryKey: ['collections'] }),
            ]),
    })
}
