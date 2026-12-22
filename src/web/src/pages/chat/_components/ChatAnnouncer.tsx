import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import { AnswerUtility } from '@/utils/AnswerUtility'
import type { Exchange } from '../_hooks/chat.reducer'

type ChatAnnouncerProps = { exchanges: Exchange[] }

type DecideAnnouncementParams = { exchange: Exchange | null; t: TFunction }

/** Speaks once when an answer starts and once when it ends, never per token. */
const ChatAnnouncer = ({ exchanges }: ChatAnnouncerProps) => {
    const { t } = useTranslation()
    const exchange = exchanges.at(-1) ?? null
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
            return ''
    }
}

export default ChatAnnouncer
