import type { TFunction } from 'i18next'
import { useTranslation } from 'react-i18next'
import type { ModelResponse } from '@/schemas/model.schema'
import { ModelUtility } from '@/utils/ModelUtility'
import { useModel } from '../../_hooks/useModel'

type DecideLabelParams = {
    model: ModelResponse | null
    isError: boolean
    t: TFunction
}

type DecideDescriptionParams = {
    model: ModelResponse | null
    label: string
    t: TFunction
}

const ChatSidebarModelBadge = () => {
    const { t } = useTranslation()
    const query = useModel()
    const model = query.data ?? null
    const label = decideLabel({ model, isError: query.isError, t })

    if (!label) return null

    const description = decideDescription({ model, label, t })
    const isReady = Boolean(model?.isReady)

    return (
        <p
            role="status"
            title={description}
            className="flex max-w-full items-center gap-2 text-xs"
        >
            <span
                aria-hidden="true"
                data-ready={isReady}
                className="size-2 shrink-0 rounded-full bg-amber-500 data-[ready=false]:motion-safe:animate-pulse data-[ready=true]:bg-emerald-600"
            />
            <span className="truncate">{label}</span>
        </p>
    )
}

const decideLabel = ({ model, isError, t }: DecideLabelParams) => {
    if (model?.isReady) return model.chatModel
    if (model) return t('header.modelPreparing')
    if (isError) return t('header.modelUnavailable')

    return null
}

const decideDescription = ({ model, label, t }: DecideDescriptionParams) => {
    if (!model?.isReady) return label

    const provider = ModelUtility.decideProviderName(model.provider)

    return t('header.modelReady', { model: model.chatModel, provider })
}

export default ChatSidebarModelBadge
