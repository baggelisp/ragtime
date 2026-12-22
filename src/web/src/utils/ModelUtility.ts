import type { ModelResponse } from '@/schemas/model.schema'

export class ModelUtility {
    static decideProviderName(
        provider: ModelResponse['provider'] | null,
    ): string | null {
        switch (provider) {
            case 'azureOpenAI':
                return 'Azure OpenAI'
            case 'ollama':
                return 'Ollama'
            case 'openAICompatible':
                return 'OpenAI API'
            default:
                return null
        }
    }
}
