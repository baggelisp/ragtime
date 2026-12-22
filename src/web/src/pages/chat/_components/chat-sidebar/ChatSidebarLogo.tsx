import { useTranslation } from 'react-i18next'

const ChatSidebarLogo = () => {
    const { t } = useTranslation()

    return (
        <div className="flex items-center gap-2.5">
            <img
                src="/favicon.svg"
                alt=""
                className="size-7 rounded-md dark:ring-1 dark:ring-line"
            />
            <h1 className="text-lg leading-none font-semibold tracking-tight">
                {t('app.name')}
            </h1>
        </div>
    )
}

export default ChatSidebarLogo
