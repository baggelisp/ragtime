import { describe, expect, it } from 'vitest'
import { ModelUtility } from '@/utils/ModelUtility'

describe('ModelUtility.decideProviderName', () => {
    it('is empty without a provider and names each one', () => {
        expect(ModelUtility.decideProviderName(null)).toBe('')
        expect(ModelUtility.decideProviderName('ollama')).toBe('Ollama')
        expect(ModelUtility.decideProviderName('azureOpenAI')).toBe(
            'Azure OpenAI',
        )
    })
})
