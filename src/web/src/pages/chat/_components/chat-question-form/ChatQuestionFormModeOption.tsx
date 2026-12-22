import type { ChatMode } from '@/constants/chat.constant'
import type { ModeControl } from '../../_hooks/mode-control'

type ChatQuestionFormModeOptionProps = {
    mode: ChatMode
    label: string
    describedBy: string | null
    modeControl: ModeControl
}

const ChatQuestionFormModeOption = ({
    mode,
    label,
    describedBy,
    modeControl,
}: ChatQuestionFormModeOptionProps) => {
    const description = describedBy ?? undefined

    const handleChange = () => modeControl.change(mode)

    return (
        <label className="relative flex min-h-10 cursor-pointer items-center rounded-full px-4 text-sm font-semibold text-muted hover:text-ink has-checked:bg-accent has-checked:text-on-accent has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent">
            <input
                type="radio"
                name="chat-mode"
                value={mode}
                checked={modeControl.mode === mode}
                onChange={handleChange}
                aria-describedby={description}
                className="absolute inset-0 cursor-pointer appearance-none rounded-full"
            />
            <span>{label}</span>
        </label>
    )
}

export default ChatQuestionFormModeOption
