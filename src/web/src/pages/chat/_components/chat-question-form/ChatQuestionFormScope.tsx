import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import type { SearchScope } from '../../_hooks/search-scope'

type ChatQuestionFormScopeProps = { id: string; scope: SearchScope }

type DecideTextParams = { scope: SearchScope; t: TFunction }

const ChatQuestionFormScope = ({ id, scope }: ChatQuestionFormScopeProps) => {
    const { t } = useTranslation()
    const text = decideText({ scope, t })

    if (!text) return null

    return (
        <p id={id} role="status" className="text-sm font-medium text-muted">
            {text}
        </p>
    )
}

const decideText = ({ scope, t }: DecideTextParams) => {
    if (!scope.collectionIds) return null
    if (scope.collectionIds.length === 0) return t('collections.noneSearched')

    return t('collections.searching', {
        selected: scope.collectionIds.length,
        count: scope.total,
    })
}

export default ChatQuestionFormScope
