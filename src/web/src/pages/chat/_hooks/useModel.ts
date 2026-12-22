import { useQuery } from '@tanstack/react-query'
import { ModelApi } from '@/api/ModelApi'
import { MODEL_POLL_MILLISECONDS } from '@/constants/chat.constant'

export const useModel = () =>
    useQuery({
        queryKey: ['model'],
        queryFn: ({ signal }) => ModelApi.get(signal),
        refetchInterval: (query) =>
            query.state.data?.isReady ? false : MODEL_POLL_MILLISECONDS,
    })
