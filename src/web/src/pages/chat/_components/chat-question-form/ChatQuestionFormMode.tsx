import { useTranslation } from 'react-i18next'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import type { ModeControl } from '../../_hooks/mode-control'
import ChatQuestionFormModeOption from './ChatQuestionFormModeOption'

type ChatQuestionFormModeProps = { modeControl: ModeControl }

const ChatQuestionFormMode = ({ modeControl }: ChatQuestionFormModeProps) => {
    const { t } = useTranslation()
    const hintId = `${QUESTION_FIELD_ID}-mode-hint`

    return (
        <div className="contents">
            <fieldset className="flex rounded-lg bg-soft p-0.5">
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
            {/* Always in sight, so choosing a mode moves nothing. */}
            <p
                id={hintId}
                className="order-last basis-full px-1 text-xs text-muted md:order-none md:min-w-0 md:flex-1 md:basis-0 md:px-0"
            >
                {t('mode.agentHint')}
            </p>
        </div>
    )
}

export default ChatQuestionFormMode
