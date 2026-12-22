import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { AnswerUtility } from '@/utils/AnswerUtility'
import type { Exchange } from '../_hooks/chat.reducer'

type ChatAnnouncerProps = { exchange: Exchange | null }

type DecideAnnouncementParams = { exchange: Exchange | null; t: TFunction }

/** Speaks once when an answer starts and once when it ends, never per token. */
const ChatAnnouncer = ({ exchange }: ChatAnnouncerProps) => {
    const { t } = useTranslation()
    const announcement = decideAnnouncement({ exchange, t })

    return (
        <p role="status" className="sr-only">
            {announcement}
        </p>
    )
}

const decideAnnouncement = ({ exchange, t }: DecideAnnouncementParams) => {
    switch (exchange?.status) {
        case 'streaming':
            return t('chat.announceWriting')
        case 'done':
            return t('chat.announceDone', {
                answer: AnswerUtility.toPlainText(exchange.answer),
            })
        case 'stopped':
            return t('chat.announceStopped')
        default:
            return null
    }
}

export default ChatAnnouncer
