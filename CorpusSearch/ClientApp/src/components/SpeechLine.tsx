import { Fragment } from "react"
import { HighlightRange } from "../api/SearchApi"
import { formatTime, Origin, SpeechHit } from "../api/SpeechApi"
import { AI_TEXT, CONFIDENCE_TEXT } from "./confidenceText"
import { markChunks, segmentChunks } from "./LineText"
import "../routes/Speech.css"

/** Confidence bands of AI lines (D174) */
export const confidenceBand = (
    confidence: number,
): "green" | "amber" | "red" =>
    confidence >= 90 ? "green" : confidence >= 60 ? "amber" : "red"

/** What the colours of AI lines mean, for whoever wants to know */
export const ConfidenceNote = () => (
    <details className="confidence-note">
        <summary>
            {CONFIDENCE_TEXT.question.en}
            {CONFIDENCE_TEXT.question.gv && ` · ${CONFIDENCE_TEXT.question.gv}`}
        </summary>
        <p>{CONFIDENCE_TEXT.answer.en}</p>
        {CONFIDENCE_TEXT.answer.gv && (
            <p lang="gv">{CONFIDENCE_TEXT.answer.gv}</p>
        )}
    </details>
)

/** "Human", "AI transcription" or "AI transcription · checked": every line says
 * who transcribed it (D4, D30), and whether a person has checked an AI one
 * (D65). A machine translation is named under it, in the same box, whose colour
 * is the transcription's confidence band; the percentage shows on pointing at
 * or tapping the box (D174, D175). Without a confidence it is grey */
export const OriginBadge = (props: {
    origin?: Origin
    confidence?: number
    checked?: boolean
    /** the English shown with the line is a machine translation */
    translated?: boolean
}) => {
    const translation = props.translated && (
        <span className="speech-badge-row">{AI_TEXT.translation}</span>
    )
    if (props.origin != "asr") {
        return (
            <>
                <span
                    className="speech-badge speech-badge-human"
                    title="Transcribed by a person"
                >
                    Human
                </span>
                {translation && (
                    <>
                        <br />
                        <span className="speech-badge speech-badge-ai">
                            {translation}
                        </span>
                    </>
                )}
            </>
        )
    }
    const confidence = props.checked ? undefined : props.confidence
    return (
        <span
            className={`speech-badge speech-badge-ai${confidence == null ? "" : ` band-${confidenceBand(confidence)}`}`}
            title={
                props.checked
                    ? "AI-generated transcript, checked against the audio by a person"
                    : confidence == null
                      ? "AI-generated transcript"
                      : undefined
            }
            data-confidence={
                confidence == null ? undefined : `${confidence}% confidence`
            }
            tabIndex={confidence == null ? undefined : 0}
        >
            <span className="speech-badge-row">
                {AI_TEXT.transcription}
                {props.checked && " · checked"}
            </span>
            {translation}
        </span>
    )
}

/** The moment a line is spoken: a control playing it in the page (onSeek, an
 * embedded player; onPlay, the popup player) when there is one, else a link
 * into the source, or the time to find by hand */
export const TimeLink = (props: {
    hit: SpeechHit
    seekable: boolean
    onSeek?: (time: number) => void
    onPlay?: () => void
}) => {
    const { hit, seekable, onSeek, onPlay } = props
    if (hit.time == null) {
        return null
    }
    const label = formatTime(hit.time)
    if (onSeek || onPlay) {
        return (
            <button
                className="speech-time"
                title="Play from here"
                onClick={() => (onSeek ? onSeek(hit.time ?? 0) : onPlay?.())}
            >
                ▶ {label}
            </button>
        )
    }
    if (hit.link == null) {
        return <span className="speech-time speech-time-plain">{label}</span>
    }
    return (
        <a
            className="speech-time"
            href={hit.link}
            target="_blank"
            rel="noreferrer"
            title={
                seekable
                    ? "Listen at the source"
                    : "Open the source and go to this time"
            }
        >
            {seekable ? "▶ " : ""}
            {label}
        </a>
    )
}

export const Highlighted = (props: {
    text?: string
    highlights?: HighlightRange[]
}) => <>{markChunks(props.text ?? "", props.highlights ?? [])}</>

/** An AI line's words, each with its confidence on pointing at or tapping it;
 * doubtful ones are shaded in their band's colour (D133) */
const ConfidentWords = (props: {
    text: string
    highlights?: HighlightRange[]
    /** one for each word of `text`; the "…" of an excerpt is not a word */
    confidences: number[]
}) => {
    let word = 0
    let start = 0
    return (
        <>
            {props.text.split(/(\s+)/).map((part, key) => {
                const chunks = segmentChunks(
                    props.highlights ?? [],
                    start,
                    part.length,
                )
                start += part.length
                const marked = markChunks(part, chunks)
                const confidence =
                    part.trim() == "" || part == "…"
                        ? undefined
                        : props.confidences[word++]
                return confidence == null || confidence < 0 ? ( // an English word has none
                    <Fragment key={key}>{marked}</Fragment>
                ) : (
                    <span
                        key={key}
                        className={`speech-word word-${confidenceBand(confidence)}`}
                        tabIndex={-1} // a tap focuses it, where there is no hover
                        data-confidence={`${confidence}%`}
                    >
                        {marked}
                    </span>
                )
            })}
        </>
    )
}

/** A long line cut to its first match with `words` words either side ("… ta
 * mee goll …"), the highlights inside the cut moved to match; a line without
 * highlights is kept. (The time link lands on that first match.) `from` is the
 * index of the first word kept. */
export const excerpt = (
    text: string,
    highlights: HighlightRange[] | undefined,
    words: number,
): { text: string; highlights?: HighlightRange[]; from: number } => {
    if (!highlights?.length) {
        return { text, highlights, from: 0 }
    }
    const tokens = [...text.matchAll(/\S+/g)].map((m) => ({
        start: m.index,
        end: m.index + m[0].length,
    }))
    const first = tokens.findIndex((t) => t.end > highlights[0].start)
    const last = tokens.filter((t) => t.start < highlights[0].end).length - 1
    const from = Math.max(0, first - words)
    const to = Math.min(tokens.length - 1, last + words)
    if (first < 0 || (from == 0 && to == tokens.length - 1)) {
        return { text, highlights, from: 0 }
    }
    const before = from > 0 ? "… " : ""
    const shift = before.length - tokens[from].start
    return {
        from,
        text:
            before +
            text.slice(tokens[from].start, tokens[to].end) +
            (to < tokens.length - 1 ? " …" : ""),
        highlights: highlights
            .filter(
                (h) => h.start >= tokens[from].start && h.end <= tokens[to].end,
            )
            .map((h) => ({ start: h.start + shift, end: h.end + shift })),
    }
}

/** A machine translation, shaded where its Manx line is doubtful (D168)*/
const MachineEnglish = (props: { hit: SpeechHit; context?: number }) => {
    const { hit, context } = props
    const text = hit.machineEnglish ?? ""
    const cut = context
        ? excerpt(text, hit.machineEnglishHighlights, context)
        : { text, highlights: hit.machineEnglishHighlights }
    const doubtful =
        hit.confidence != null && confidenceBand(hit.confidence) == "red"
    return (
        <span className="speech-english">
            <span className={doubtful ? "speech-doubtful" : undefined}>
                <Highlighted text={cut.text} highlights={cut.highlights} />
            </span>
        </span>
    )
}

/** One line of a recording: time, speaker, Manx (and English), and who transcribed it */
export const SpeechLine = (props: {
    hit: SpeechHit
    seekable: boolean
    onSeek?: (time: number) => void
    onPlay?: () => void
    showEnglish: boolean
    /** search results: cut long lines to the matches and this many words either side */
    context?: number
    /** a recording's page: the speaker is named above the lines, not in them */
    hideSpeaker?: boolean
}) => {
    const { hit, context } = props
    const manx = context
        ? excerpt(hit.manx, hit.manxHighlights, context)
        : { text: hit.manx, highlights: hit.manxHighlights, from: 0 }
    const english =
        context && hit.english
            ? excerpt(hit.english, hit.englishHighlights, context)
            : { text: hit.english, highlights: hit.englishHighlights }
    const machineEnglish =
        props.showEnglish && !hit.english && !!hit.machineEnglish
    return (
        <li className="speech-line">
            <span className="speech-line-time">
                <TimeLink
                    hit={hit}
                    seekable={props.seekable}
                    onSeek={props.onSeek}
                    onPlay={props.onPlay}
                />
            </span>
            <span className="speech-line-text">
                {hit.speaker && !props.hideSpeaker && (
                    <span className="speech-speaker">{hit.speaker}</span>
                )}
                <span className="speech-manx">
                    {hit.language == "en" && (
                        <span className="speech-badge speech-badge-language">
                            English
                        </span>
                    )}
                    {hit.wordConfidences ? (
                        <ConfidentWords
                            text={manx.text}
                            highlights={manx.highlights}
                            confidences={hit.wordConfidences.slice(manx.from)}
                        />
                    ) : (
                        <Highlighted
                            text={manx.text}
                            highlights={manx.highlights}
                        />
                    )}
                </span>
                {props.showEnglish && hit.english && (
                    <span className="speech-english">
                        <Highlighted
                            text={english.text}
                            highlights={english.highlights}
                        />
                    </span>
                )}
                {machineEnglish && (
                    <MachineEnglish hit={hit} context={context} />
                )}
            </span>
            <span className="speech-line-origin">
                {hit.manx && ( // music has no text
                    <OriginBadge
                        origin={hit.origin}
                        confidence={hit.confidence}
                        checked={hit.status == "checked"}
                        translated={machineEnglish}
                    />
                )}
            </span>
        </li>
    )
}
