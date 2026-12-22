import eslint from '@eslint/js'
import reactHooks from 'eslint-plugin-react-hooks'
import globals from 'globals'
import tseslint from 'typescript-eslint'

export default tseslint.config(
    { ignores: ['dist'] },
    {
        files: ['**/*.{ts,tsx}'],
        extends: [
            eslint.configs.recommended,
            tseslint.configs.strict,
            reactHooks.configs.flat.recommended,
        ],
        languageOptions: { globals: globals.browser },
        rules: {
            'no-console': 'error',
            'max-params': ['error', 2],
            // Utilities are classes with static methods by convention.
            '@typescript-eslint/no-extraneous-class': 'off',
            '@typescript-eslint/consistent-type-assertions': [
                'error',
                { assertionStyle: 'never' },
            ],
        },
    },
)
