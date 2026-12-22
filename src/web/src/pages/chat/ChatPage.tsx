import { useTranslation } from 'react-i18next'

const ChatPage = () => {
    const { t } = useTranslation()

    return (
        <main className="flex min-h-dvh flex-col items-center justify-center gap-2 p-4">
            <h1 className="text-3xl font-semibold">{t('app.name')}</h1>
            <p>{t('app.tagline')}</p>
        </main>
    )
}

export default ChatPage
