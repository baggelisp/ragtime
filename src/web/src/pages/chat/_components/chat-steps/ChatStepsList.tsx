import { useTranslation } from 'react-i18next'
import type { ToolStep } from '@/schemas/chat.schema'
import ChatStepsItem from './ChatStepsItem'

type ChatStepsListProps = {
    isRunning: boolean
    steps: ToolStep[]
}

const ChatStepsList = ({ isRunning, steps }: ChatStepsListProps) => {
    const { t } = useTranslation()

    return (
        <ol
            aria-label={t('steps.title')}
            className="flex flex-col gap-1.5 border-l-2 border-line pl-3 text-sm text-muted"
        >
            {steps.map((step) => (
                <ChatStepsItem
                    key={step.id}
                    step={step}
                    isRunning={isRunning}
                />
            ))}
        </ol>
    )
}

export default ChatStepsList
