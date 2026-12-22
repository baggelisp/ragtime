import { useQuery } from '@tanstack/react-query'
import { DocumentsApi } from '@/api/DocumentsApi'
import type { Citation } from '@/schemas/chat.schema'

export const usePassage = (citation: Citation) =>
    useQuery({
        queryKey: ['passage', citation.documentId, citation.chunkId],
        queryFn: () => DocumentsApi.getPassage(citation),
        retry: false,
    })
