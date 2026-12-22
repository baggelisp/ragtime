import { useTranslation } from 'react-i18next'
import type { ToolStep } from '@/schemas/chat.schema'
import { ToolStepUtility } from '@/utils/ToolStepUtility'
import ChatStepsIcon from './ChatStepsIcon'

type ChatStepsItemProps = {
    isRunning: boolean
    step: ToolStep
}

const ChatStepsItem = ({ isRunning, step }: ChatStepsItemProps) => {
    const { t } = useTranslation()
    const { key, detail } = ToolStepUtility.decideSentence(step)
    const sentence = t(key, { detail })

    return (
        <li className="flex items-start gap-2 motion-safe:animate-rise">
            <ChatStepsIcon step={step} isRunning={isRunning} />
            <span className="min-w-0 wrap-anywhere">{sentence}</span>
        </li>
    )
}

export default ChatStepsItem
