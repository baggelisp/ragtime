import { useMutation, useQueryClient } from '@tanstack/react-query'
import { DocumentsApi } from '@/api/DocumentsApi'

export const useDeleteDocument = () => {
    const queryClient = useQueryClient()

    return useMutation({
        mutationFn: (id: string) => DocumentsApi.remove(id),
        onSettled: () =>
            queryClient.invalidateQueries({ queryKey: ['documents'] }),
    })
}
