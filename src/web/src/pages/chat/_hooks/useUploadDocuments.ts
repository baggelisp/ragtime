import { useMutation, useQueryClient } from '@tanstack/react-query'
import { DocumentsApi } from '@/api/DocumentsApi'
import { HttpUtility } from '@/utils/HttpUtility'
import { UploadUtility, type CheckUploadParams } from '@/utils/UploadUtility'

export const useUploadDocuments = () => {
    const queryClient = useQueryClient()

    return useMutation({
        // One request per file, one after the other, so the server's file limit is counted in order.
        mutationFn: async (params: CheckUploadParams) => {
            const { accepted, rejected } = UploadUtility.check(params)

            for (const file of accepted) {
                try {
                    await DocumentsApi.upload(file)
                } catch (error) {
                    const code = HttpUtility.decideErrorCode(error)
                    rejected.push({ fileName: file.name, code })
                }
                await queryClient.invalidateQueries({
                    queryKey: ['documents'],
                })
            }

            return rejected
        },
    })
}
