import { ArrowUp, Square } from 'lucide-react'
import { useTranslation } from 'react-i18next'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import { useFocusRescue } from '../../_hooks/useFocusRescue'

type ChatQuestionFormActionProps = {
    isDisabled: boolean
    isStreaming: boolean
    onStop: () => void
}

const ChatQuestionFormAction = ({
    isDisabled,
    isStreaming,
    onStop,
}: ChatQuestionFormActionProps) => {
    const { t } = useTranslation()
    const rescueRef = useFocusRescue(QUESTION_FIELD_ID)

    // The keys keep a click on Stop from landing on a button that just became Send.
    if (isStreaming) {
        return (
            <button
                key="stop"
                ref={rescueRef}
                type="button"
                onClick={onStop}
                className="flex min-h-10 min-w-10 shrink-0 items-center justify-center gap-2 rounded-full border border-line px-3 text-sm font-medium md:px-4"
            >
                <Square aria-hidden="true" className="size-3 fill-current" />
                <span className="sr-only md:not-sr-only">{t('chat.stop')}</span>
            </button>
        )
    }

    return (
        <button
            key="send"
            type="submit"
            disabled={isDisabled}
            aria-label={t('chat.send')}
            className="flex size-10 shrink-0 items-center justify-center rounded-full bg-accent text-on-accent disabled:opacity-50"
        >
            <ArrowUp aria-hidden="true" className="size-5" />
        </button>
    )
}

export default ChatQuestionFormAction
