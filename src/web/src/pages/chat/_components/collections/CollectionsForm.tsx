import { Plus } from 'lucide-react'
import { useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { useToggle } from '../../_hooks/useToggle'
import CollectionsFormPanel from './CollectionsFormPanel'

const CollectionsForm = () => {
    const { t } = useTranslation()
    const fields = useToggle()
    const buttonRef = useRef<HTMLButtonElement>(null)

    const handleDone = () => {
        fields.close()
        buttonRef.current?.focus()
    }

    return (
        <div className="flex flex-col items-start gap-2">
            <button
                ref={buttonRef}
                type="button"
                aria-expanded={fields.isOn}
                onClick={fields.toggle}
                className="flex min-h-10 items-center gap-1.5 rounded-full px-2 text-sm font-semibold hover:bg-surface"
            >
                <Plus aria-hidden="true" className="size-4" />
                {t('collections.new')}
            </button>
            <CollectionsFormPanel isVisible={fields.isOn} onDone={handleDone} />
        </div>
    )
}

export default CollectionsForm
