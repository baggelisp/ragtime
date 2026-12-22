import { ArrowUp, Square } from 'lucide-react'
import { useTranslation } from 'react-i18next'

type ChatQuestionFormActionProps = {
    isStreaming: boolean
    onStop: () => void
}

const ChatQuestionFormAction = ({
    isStreaming,
    onStop,
}: ChatQuestionFormActionProps) => {
    const { t } = useTranslation()

    // The keys keep a click on Stop from landing on a button that just became Send.
    if (isStreaming) {
        return (
            <button
                key="stop"
                type="button"
                onClick={onStop}
                className="flex min-h-10 min-w-10 shrink-0 items-center justify-center gap-2 rounded-xl border border-accent px-3 md:px-4 text-sm font-semibold"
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
            aria-label={t('chat.send')}
            className="flex size-10 shrink-0 items-center justify-center rounded-xl bg-accent text-on-accent"
        >
            <ArrowUp aria-hidden="true" className="size-5" />
        </button>
    )
}

export default ChatQuestionFormAction
