import type { KeyboardEvent } from 'react'
import { useTranslation } from 'react-i18next'
import { QUESTION_FIELD_ID } from '@/constants/element.constant'
import type { QuestionValues } from '@/schemas/question.schema'
import type { ModeControl } from '../../_hooks/mode-control'
import type { SearchScope } from '../../_hooks/search-scope'
import { useQuestionForm } from '../../_hooks/useQuestionForm'
import ChatQuestionFormAction from './ChatQuestionFormAction'
import ChatQuestionFormError from './ChatQuestionFormError'
import ChatQuestionFormMode from './ChatQuestionFormMode'
import ChatQuestionFormScope from './ChatQuestionFormScope'

type ChatQuestionFormProps = {
    isAutoFocused: boolean
    isStreaming: boolean
    scope: SearchScope
    modeControl: ModeControl
    onAsk: (question: string) => void
    onStop: () => void
}

const ChatQuestionForm = ({
    isAutoFocused,
    isStreaming,
    scope,
    modeControl,
    onAsk,
    onStop,
}: ChatQuestionFormProps) => {
    const { t } = useTranslation()
    const { form, field } = useQuestionForm(t)
    const errorId = `${QUESTION_FIELD_ID}-error`
    const errorMessage = form.formState.errors.question?.message ?? null
    const isInvalid = errorMessage !== null
    const scopeId = `${QUESTION_FIELD_ID}-scope`
    const describedBy = `${errorId} ${scopeId}`
    const isBlocked = scope.collectionIds?.length === 0

    const submitQuestion = ({ question }: QuestionValues) => {
        onAsk(question)
        form.reset()
    }
    const handleFormSubmit = form.handleSubmit(submitQuestion)
    const handleSubmit = (event: { preventDefault: () => void }) => {
        event.preventDefault()
        // The text stays in the field until it can be sent.
        if (!isStreaming && !isBlocked) void handleFormSubmit()
    }
    const handleKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
        const isSend =
            event.key === 'Enter'
            && !event.shiftKey
            && !event.nativeEvent.isComposing
        if (!isSend) return

        event.preventDefault()
        event.currentTarget.form?.requestSubmit()
    }

    return (
        <form
            noValidate
            onSubmit={handleSubmit}
            className="sticky bottom-0 z-10 flex flex-col gap-2 border-t border-line bg-paper px-4 py-3 md:px-8"
        >
            <ChatQuestionFormScope id={scopeId} scope={scope} />
            <ChatQuestionFormMode modeControl={modeControl} />
            <div className="flex max-w-3xl items-end gap-2 rounded-2xl border border-field bg-surface p-2 shadow-sm focus-within:border-accent focus-within:ring-2 focus-within:ring-accent/40">
                <label htmlFor={QUESTION_FIELD_ID} className="sr-only">
                    {t('chat.questionLabel')}
                </label>
                <textarea
                    id={QUESTION_FIELD_ID}
                    rows={1}
                    autoFocus={isAutoFocused}
                    placeholder={t('chat.questionPlaceholder')}
                    aria-invalid={isInvalid}
                    aria-describedby={describedBy}
                    onKeyDown={handleKeyDown}
                    className="field-sizing-content max-h-40 min-h-10 min-w-0 flex-1 resize-none bg-transparent px-2 py-2 text-base outline-none placeholder:text-muted"
                    name={field.name}
                    value={field.value}
                    onChange={field.onChange}
                    onBlur={field.onBlur}
                />
                <ChatQuestionFormAction
                    isDisabled={isBlocked}
                    isStreaming={isStreaming}
                    onStop={onStop}
                />
            </div>
            <ChatQuestionFormError id={errorId} message={errorMessage} />
            <p className="flex max-w-3xl flex-wrap justify-between gap-x-4 text-xs text-muted">
                <span>{t('chat.disclaimer')}</span>
                <span className="hidden md:inline">
                    {t('chat.questionHint')}
                </span>
            </p>
        </form>
    )
}

export default ChatQuestionForm
