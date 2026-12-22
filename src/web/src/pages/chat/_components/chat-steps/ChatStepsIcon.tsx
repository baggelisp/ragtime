import { Check, Circle, LoaderCircle, X } from 'lucide-react'
import type { ToolStep } from '@/schemas/chat.schema'

type ChatStepsIconProps = {
    isRunning: boolean
    step: ToolStep
}

const CLASS_NAME = 'mt-0.5 size-4 shrink-0'

const ChatStepsIcon = ({ isRunning, step }: ChatStepsIconProps) => {
    switch (step.status) {
        case 'finished':
            return <Check aria-hidden="true" className={CLASS_NAME} />
        case 'failed':
            return <X aria-hidden="true" className={CLASS_NAME} />
        default:
            // A stopped answer leaves its last step open: nothing spins then.
            if (!isRunning) {
                return <Circle aria-hidden="true" className={CLASS_NAME} />
            }

            return (
                <LoaderCircle
                    aria-hidden="true"
                    className="mt-0.5 size-4 shrink-0 motion-safe:animate-spin"
                />
            )
    }
}

export default ChatStepsIcon
