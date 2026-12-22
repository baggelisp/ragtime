import { useTranslation } from 'react-i18next'

const ChatEmptyState = () => {
    const { t } = useTranslation()

    return (
        <section className="flex flex-col items-center gap-4 px-4 pt-8 text-center motion-safe:animate-rise">
            <span
                aria-hidden="true"
                className="orb size-16 rounded-full md:size-20"
            />
            <h2 className="pt-6 text-2xl tracking-tight text-balance md:text-3xl">
                {t('empty.title')}
            </h2>
            <p className="max-w-lg text-sm text-pretty text-muted">
                {t('empty.lead')}
            </p>
        </section>
    )
}

export default ChatEmptyState
