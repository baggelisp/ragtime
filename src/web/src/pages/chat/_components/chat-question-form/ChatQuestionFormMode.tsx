import { useTranslation } from 'react-i18next'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import type { ModeControl } from '../../_hooks/mode-control'
import ChatQuestionFormModeOption from './ChatQuestionFormModeOption'

type ChatQuestionFormModeProps = { modeControl: ModeControl }

const ChatQuestionFormMode = ({ modeControl }: ChatQuestionFormModeProps) => {
    const { t } = useTranslation()
    const hintId = `${QUESTION_FIELD_ID}-mode-hint`
    const isAgent = modeControl.mode === 'agent'

    return (
        <div className="flex max-w-3xl flex-wrap items-center gap-x-3 gap-y-1">
            <fieldset className="flex rounded-full border border-field bg-surface p-0.5">
                <legend className="sr-only">{t('mode.legend')}</legend>
                <ChatQuestionFormModeOption
                    mode="answer"
                    label={t('mode.answer')}
                    describedBy={null}
                    modeControl={modeControl}
                />
                <ChatQuestionFormModeOption
                    mode="agent"
                    label={t('mode.agent')}
                    describedBy={hintId}
                    modeControl={modeControl}
                />
            </fieldset>
            {/* On a phone the line shows only once it matters. */}
            <p
                id={hintId}
                data-selected={isAgent}
                className="hidden min-w-0 flex-1 basis-52 text-xs text-muted data-[selected=true]:block md:block"
            >
                {t('mode.agentHint')}
            </p>
        </div>
    )
}

export default ChatQuestionFormMode
