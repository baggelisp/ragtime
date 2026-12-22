import type { UseQueryResult } from '@tanstack/react-query'
import { useTranslation } from 'react-i18next'
import { ERROR_CODES } from '@/constants/errorCode.constant'
import type { Passage } from '@/schemas/document.schema'
import { ErrorUtility } from '@/utils/ErrorUtility'
import { HttpUtility } from '@/utils/HttpUtility'
import PassageDialogRetry from './PassageDialogRetry'

type PassageDialogBodyProps = { passage: UseQueryResult<Passage> }

const PassageDialogBody = ({ passage }: PassageDialogBodyProps) => {
    const { t } = useTranslation()

    const handleRetry = () => void passage.refetch()

    if (passage.isPending) {
        return <p className="text-muted">{t('passage.loading')}</p>
    }

    if (passage.isError) {
        const code = HttpUtility.decideErrorCode(passage.error)
        const canRetry = code !== ERROR_CODES.passageNotFound

        return (
            <div role="alert" className="flex flex-col items-start gap-3">
                <p className="text-danger">
                    {t(ErrorUtility.decideMessageKey(code))}
                </p>
                <PassageDialogRetry
                    isVisible={canRetry}
                    onRetry={handleRetry}
                />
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
