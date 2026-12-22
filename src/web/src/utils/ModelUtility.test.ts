import { describe, expect, it } from 'vitest'
import { ModelUtility } from '@/utils/ModelUtility'

describe('ModelUtility.decideProviderName', () => {
    it('is absent without a provider and names each one', () => {
        expect(ModelUtility.decideProviderName(null)).toBeNull()
        expect(ModelUtility.decideProviderName('ollama')).toBe('Ollama')
        expect(ModelUtility.decideProviderName('azureOpenAI')).toBe(
            'Azure OpenAI',
        )
    })
})
