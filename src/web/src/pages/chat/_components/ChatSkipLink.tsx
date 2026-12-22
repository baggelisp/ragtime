import type { MouseEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'

const ChatSkipLink = () => {
    const { t } = useTranslation()

    // Following the fragment would add a history entry, which starts the view over.
    const handleClick = (event: MouseEvent) => {
        event.preventDefault()
        document.getElementById(QUESTION_FIELD_ID)?.focus()
    }

    return (
        <a
            href={`#${QUESTION_FIELD_ID}`}
            onClick={handleClick}
            className="sr-only z-30 rounded-md bg-mark px-4 py-3 font-medium text-on-mark focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
        >
            {t('app.skipToChat')}
        </a>
    )
}

export default ChatSkipLink
