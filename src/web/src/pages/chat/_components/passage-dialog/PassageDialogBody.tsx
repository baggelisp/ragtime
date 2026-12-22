import type { UseQueryResult } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import type { Passage } from '@/schemas/document.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'

type PassageDialogBodyProps = { passage: UseQueryResult<Passage> }

const PassageDialogBody = ({ passage }: PassageDialogBodyProps) => {
    const { t } = useTranslation()

    const handleRetry = () => void passage.refetch()

    if (passage.isPending) {
        return <p className="text-muted">{t('passage.loading')}</p>
    }

    if (passage.isError) {
        const code = HttpUtility.decideErrorCode(passage.error)

        return (
            <div role="alert" className="flex flex-col items-start gap-3">
                <p className="text-danger">
                    {t(ErrorUtility.decideMessageKey(code))}
                </p>
                <button
                    type="button"
                    onClick={handleRetry}
                    className="min-h-10 rounded-full bg-accent px-4 text-sm font-semibold text-on-accent"
                >
                    {t('passage.retry')}
                </button>
            </div>
        )
    }

    const passageNumber = passage.data.index + 1

    return (
        <figure className="flex flex-col gap-3">
            <blockquote className="border-l-4 border-mark pl-4 font-serif text-lg leading-8 whitespace-pre-line">
                {passage.data.text}
            </blockquote>
            <figcaption className="text-xs text-muted">
                {t('passage.number', { number: passageNumber })}
            </figcaption>
        </figure>
    )
}

export default PassageDialogBody
