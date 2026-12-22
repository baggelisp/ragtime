import { modelSchema, type ModelResponse } from '@/schemas/model.schema'
import { HttpUtility } from '@/utils/HttpUtility'

export class ModelApi {
    static async get(signal: AbortSignal): Promise<ModelResponse> {
        const response = await HttpUtility.request('/api/model', { signal })

        return modelSchema.parse(await response.json())
    }
}
