import CollectionsFormFields from './CollectionsFormFields'

type CollectionsFormPanelProps = { isVisible: boolean; onDone: () => void }

// The fields mount only while open, which also empties them.
const CollectionsFormPanel = ({
    isVisible,
    onDone,
}: CollectionsFormPanelProps) => {
    if (!isVisible) return null

    return <CollectionsFormFields onDone={onDone} />
}

export default CollectionsFormPanel
