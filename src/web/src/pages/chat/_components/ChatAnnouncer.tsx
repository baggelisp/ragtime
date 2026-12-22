import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import type { ToolStep } from '@/schemas/chat.schema'
import { AnswerUtility } from '@/utils/AnswerUtility'
import { ToolStepUtility } from '@/utils/ToolStepUtility'
import type { Exchange } from '../_hooks/chat.reducer'

type ChatAnnouncerProps = { exchange: Exchange | null }

type DecideAnnouncementParams = { exchange: Exchange | null; t: TFunction }

/** Speaks when an answer starts, at each step of the agent and at the end, never per token. */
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
        case 'streaming': {
            const step = decideStep(exchange)
            if (!step) return t('chat.announceWriting')
            const { key, detail } = ToolStepUtility.decideSentence(step)

            return t(key, { detail })
        }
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

/** The step to speak of: the one running, or the last one until text follows. */
const decideStep = ({ steps, answer }: Exchange): ToolStep | null => {
    const running = steps.findLast((step) => step.status === 'started')
    if (running) return running
    if (answer) return null

    return steps.at(-1) ?? null
}

export default ChatAnnouncer
