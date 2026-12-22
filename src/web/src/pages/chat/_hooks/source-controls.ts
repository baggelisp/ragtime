import type { Citation } from '@/schemas/chat.schema'

/** What the citations of one answer and its source cards share. */
export type SourceControls = {
    citations: Citation[]
    activeIndex: number | null
    activate: (index: number | null) => void
    open: (citation: Citation) => void
}
