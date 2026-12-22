export const TOOL_STEP_KEYS = {
    search_documents: {
        started: {
            detailed: 'steps.search.started',
            plain: 'steps.search.startedPlain',
        },
        finished: {
            detailed: 'steps.search.finished',
            plain: 'steps.search.finishedPlain',
        },
        failed: {
            detailed: 'steps.search.failed',
            plain: 'steps.search.failedPlain',
        },
    },
    list_documents: {
        started: { detailed: null, plain: 'steps.list.started' },
        finished: { detailed: null, plain: 'steps.list.finished' },
        failed: { detailed: null, plain: 'steps.list.failed' },
    },
    summarize_document: {
        started: {
            detailed: 'steps.summarize.started',
            plain: 'steps.summarize.startedPlain',
        },
        finished: {
            detailed: 'steps.summarize.finished',
            plain: 'steps.summarize.finishedPlain',
        },
        failed: {
            detailed: 'steps.summarize.failed',
            plain: 'steps.summarize.failedPlain',
        },
    },
} as const

/** For a tool this version does not know. */
export const OTHER_STEP_KEYS = {
    started: { detailed: null, plain: 'steps.other.started' },
    finished: { detailed: null, plain: 'steps.other.finished' },
    failed: { detailed: null, plain: 'steps.other.failed' },
} as const
