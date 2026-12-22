import { useQuery } from '@tanstack/react-query'
import { DocumentsApi } from '@/api/DocumentsApi'
import { DOCUMENTS_POLL_MILLISECONDS } from '@/constants/document.constant'

export const useDocuments = () =>
    useQuery({
        queryKey: ['documents'],
        queryFn: ({ signal }) => DocumentsApi.list(signal),
        refetchInterval: (query) => {
            const isProcessing = query.state.data?.some(
                (document) => document.status === 'processing',
            )

            return isProcessing ? DOCUMENTS_POLL_MILLISECONDS : false
        },
    })
