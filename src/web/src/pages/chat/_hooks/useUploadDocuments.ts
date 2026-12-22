import { useMutation, useQueryClient } from '@tanstack/react-query'
import { DocumentsApi } from '@/api/DocumentsApi'
import { HttpUtility } from '@/utils/HttpUtility'
import { UploadUtility, type CheckUploadParams } from '@/utils/UploadUtility'

type UploadDocumentsParams = CheckUploadParams & {
    collectionId: string | null
}

export const useUploadDocuments = () => {
    const queryClient = useQueryClient()

    return useMutation({
        // One request per file, one after the other, so the server's file limit is counted in order.
        mutationFn: async ({
            collectionId,
            ...params
        }: UploadDocumentsParams) => {
            const { accepted, rejected } = UploadUtility.check(params)

            for (const file of accepted) {
                try {
                    await DocumentsApi.upload({ file, collectionId })
                } catch (error) {
                    const code = HttpUtility.decideErrorCode(error)
                    rejected.push({ fileName: file.name, code })
                }
                // The first upload creates "My documents", and every one changes a count.
                await Promise.all([
                    queryClient.invalidateQueries({ queryKey: ['documents'] }),
                    queryClient.invalidateQueries({
                        queryKey: ['collections'],
                    }),
                ])
            }

            return rejected
        },
    })
}
