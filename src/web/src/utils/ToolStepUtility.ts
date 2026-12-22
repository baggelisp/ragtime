import { OTHER_STEP_KEYS, TOOL_STEP_KEYS } from '@/constants/toolStep.constant'
import type { ToolStep } from '@/schemas/chat.schema'
import { FileNameUtility } from '@/utils/FileNameUtility'

// A map, so that a tool named "toString" finds nothing.
const KEYS_BY_TOOL = new Map(Object.entries(TOOL_STEP_KEYS))

export class ToolStepUtility {
    /** The key of the sentence for a step, and what to put in it. */
    static decideSentence({ name, status, detail }: ToolStep) {
        const keys = (KEYS_BY_TOOL.get(name) ?? OTHER_STEP_KEYS)[status]
        if (!detail || !keys.detailed) return { key: keys.plain, detail: null }

        return {
            key: keys.detailed,
            // Only a summary is about a file. A search query stays as written.
            detail:
                name === 'summarize_document'
                    ? FileNameUtility.toTitle(detail)
                    : detail,
        }
    }
}
