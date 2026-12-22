import {
    Ban,
    Combine,
    Eye,
    FileText,
    GitCompare,
    Layers,
    Scale,
    ShieldAlert,
} from 'lucide-react'

export const EXAMPLE_QUESTIONS = [
    {
        icon: Ban,
        topicKey: 'examples.prohibited.topic',
        questionKey: 'examples.prohibited.question',
    },
    {
        icon: ShieldAlert,
        topicKey: 'examples.highRisk.topic',
        questionKey: 'examples.highRisk.question',
    },
    {
        icon: Eye,
        topicKey: 'examples.transparency.topic',
        questionKey: 'examples.transparency.question',
    },
    {
        icon: Scale,
        topicKey: 'examples.fines.topic',
        questionKey: 'examples.fines.question',
    },
] as const

export const AGENT_EXAMPLE_QUESTIONS = [
    {
        icon: FileText,
        topicKey: 'agentExamples.summary.topic',
        questionKey: 'agentExamples.summary.question',
    },
    {
        icon: Layers,
        topicKey: 'agentExamples.overview.topic',
        questionKey: 'agentExamples.overview.question',
    },
    {
        icon: GitCompare,
        topicKey: 'agentExamples.compare.topic',
        questionKey: 'agentExamples.compare.question',
    },
    {
        icon: Combine,
        topicKey: 'agentExamples.combine.topic',
        questionKey: 'agentExamples.combine.question',
    },
] as const
