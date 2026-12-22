import { useQuery } from '@tanstack/react-query'
import { CollectionsApi } from '@/api/CollectionsApi'

export const useCollections = () =>
    useQuery({
        queryKey: ['collections'],
        queryFn: ({ signal }) => CollectionsApi.list(signal),
    })
