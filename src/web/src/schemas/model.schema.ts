import { z } from 'zod'

export const modelSchema = z.object({
    provider: z.enum(['ollama', 'azureOpenAI', 'openAICompatible']),
    chatModel: z.string(),
    isReady: z.boolean(),
})

export type ModelResponse = z.infer<typeof modelSchema>
