import type { UseQueryResult } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { Link } from 'react-router'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import { ASK_STATE, NEW_CONVERSATION_PATH } from '@/constants/route.constant'
import type { Conversation } from '@/schemas/conversation.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import LoadAlert from '../LoadAlert'
import InlineAlert from '../InlineAlert'

type ChatThreadStatusProps = { conversation: UseQueryResult<Conversation> }

const ChatThreadStatus = ({ conversation }: ChatThreadStatusProps) => {
    const { t } = useTranslation()

    const handleRetry = () => void conversation.refetch()

    if (!conversation.error) {
        return (
            <main className="flex flex-1 items-center justify-center p-6 text-muted">
                <p role="status">{t('history.loading')}</p>
            </main>
        )
    }

    const code = HttpUtility.decideErrorCode(conversation.error)
    const isMissing = code === ERROR_CODES.conversationNotFound
    const missingMessage = decideMessage(
        isMissing,
        t(ErrorUtility.decideMessageKey(code)),
    )
    const retryError = decideRetryError(isMissing, conversation.error)

    return (
        <main className="flex flex-1 flex-col items-center justify-center gap-4 p-6">
            <InlineAlert message={missingMessage} />
            <LoadAlert error={retryError} onRetry={handleRetry} />
            <Link
                to={NEW_CONVERSATION_PATH}
                state={ASK_STATE}
                className="flex min-h-10 items-center rounded-full bg-accent px-5 text-sm font-semibold text-on-accent"
            >
                {t('history.newQuestion')}
            </Link>
        </main>
    )
}

// A missing conversation stays missing, so only other failures offer a retry.
const decideMessage = (isMissing: boolean, message: string) => {
    if (isMissing) return message

    return null
}

const decideRetryError = (isMissing: boolean, error: Error) => {
    if (isMissing) return null

    return error
}

export default ChatThreadStatus
