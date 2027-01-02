import { afterEach, describe, expect, it, vi } from "vitest"
import { cleanup, fireEvent, render, screen } from "@testing-library/react"
import {
    confidenceBand,
    ConfidenceNote,
    excerpt,
    OriginBadge,
    SpeechLine,
} from "./SpeechLine"
import { formatTime, SpeechHit, youTubeId } from "../api/SpeechApi"

afterEach(cleanup)

const hit: SpeechHit = {
    lineNumber: 2,
    manx: "va moddey mooar echey",
    english: "there was a big dog at him",
    origin: "asr",
    confidence: 72,
    manxHighlights: [{ start: 3, end: 9 }],
    time: 75,
    link: "https://www.youtube.com/watch?v=abcdefghijk&t=75s",
}

describe("confidenceBand", () => {
    it("bands AI confidence (D174)", () => {
        expect(confidenceBand(90)).toBe("green")
        expect(confidenceBand(89)).toBe("amber")
        expect(confidenceBand(60)).toBe("amber")
        expect(confidenceBand(59)).toBe("red")
    })
})

describe("ConfidenceNote", () => {
    it("says what the colours mean", () => {
        const { container } = render(<ConfidenceNote />)
        screen.getByText("What do the colours mean?")
        expect(container.textContent).toContain("green 90% or more")
    })
})

describe("OriginBadge", () => {
    it("shows an AI line's confidence, coloured by its band", () => {
        const { container } = render(
            <OriginBadge origin="asr" confidence={95} />,
        )
        expect(
            container
                .querySelector(".speech-badge")
                ?.getAttribute("data-confidence"),
        ).toBe("95% confidence")
        expect(container.textContent).not.toContain("%")
        expect(container.querySelector(".band-green")).not.toBeNull()
    })

    it("shows a checked AI line without a confidence", () => {
        const { container } = render(
            <SpeechLine
                hit={{ ...hit, status: "checked", confidence: 72 }}
                seekable={true}
                showEnglish={false}
            />,
        )
        screen.getByText("AI transcription · checked")
        expect(container.textContent).not.toContain("%")
    })

    it("marks an English line, and no other, with its language; it has no confidence", () => {
        const pills = (language?: string, confidence?: number) => {
            const { container } = render(
                <SpeechLine
                    hit={{ ...hit, language, confidence }}
                    seekable={true}
                    showEnglish={false}
                />,
            )
            return [...container.querySelectorAll(".speech-badge")].map(
                (b) => b.textContent,
            )
        }
        expect(pills("en")).toEqual(["English", "AI transcription"])
        expect(pills("mixed", 72)).toEqual(["AI transcription"])
        expect(pills(undefined, 72)).toEqual(["AI transcription"])
    })

    it("shows no badge on music, which has no text", () => {
        const { container } = render(
            <SpeechLine
                hit={{
                    ...hit,
                    manx: "",
                    english: undefined,
                    confidence: undefined,
                    manxHighlights: undefined,
                    speaker: "Music",
                }}
                seekable
                showEnglish
            />,
        )
        expect(container.querySelector(".speech-badge")).toBeNull()
    })

    it("marks human lines", () => {
        render(<OriginBadge origin="human" />)
        screen.getByText("Human")
    })
})

describe("SpeechLine", () => {
    it("links to the moment at the source, and highlights the match", () => {
        const { container } = render(
            <SpeechLine hit={hit} seekable={true} showEnglish={false} />,
        )
        const link = screen.getByRole("link", { name: /1:15/ })
        expect(link.getAttribute("href")).toBe(hit.link)
        expect(container.querySelector("mark")?.textContent).toBe("moddey")
        expect(screen.queryByText(hit.english ?? "")).toBeNull()
    })

    it("seeks an embedded player instead, when given one", () => {
        const onSeek = vi.fn()
        render(
            <SpeechLine
                hit={hit}
                seekable={true}
                showEnglish={true}
                onSeek={onSeek}
            />,
        )
        fireEvent.click(screen.getByRole("button", { name: /1:15/ }))
        expect(onSeek).toHaveBeenCalledWith(75)
        screen.getByText(hit.english ?? "")
    })

    it("shows the time as text when there is no link", () => {
        render(
            <SpeechLine
                hit={{ ...hit, link: undefined }}
                seekable={false}
                showEnglish={false}
            />,
        )
        expect(screen.queryByRole("link")).toBeNull()
        screen.getByText("1:15")
    })
})

describe("the confidence of each AI word", () => {
    const words = (over: Partial<SpeechHit>, context?: number) => {
        const { container } = render(
            <SpeechLine
                hit={{ ...hit, wordConfidences: [95, 41, 89, 90], ...over }}
                seekable={true}
                showEnglish={false}
                context={context}
            />,
        )
        const spans = [...container.querySelectorAll(".speech-word")]
        return {
            container,
            shown: spans.map(
                (w) =>
                    `${w.textContent} ${w.getAttribute("data-confidence")} ${w.className.split("word-")[1]}`,
            ),
        }
    }

    it("is on the word, in its band, with the match still highlighted", () => {
        const { container, shown } = words({})
        expect(shown).toEqual([
            "va 95% green",
            "moddey 41% red",
            "mooar 89% amber",
            "echey 90% green",
        ])
        expect(container.querySelector("mark")?.textContent).toBe("moddey")
        expect(container.querySelector(".speech-manx")?.textContent).toBe(
            hit.manx,
        )
    })

    it("stays with its word when a long line is cut", () => {
        const { shown } = words({ manxHighlights: [{ start: 10, end: 15 }] }, 1)
        expect(shown).toEqual([
            "moddey 41% red",
            "mooar 89% amber",
            "echey 90% green",
        ])
    })

    it("is absent from human lines", () => {
        expect(
            words({ origin: "human", wordConfidences: undefined }).shown,
        ).toEqual([])
    })
})

describe("formatTime", () => {
    it("formats seconds as m:ss, or h:mm:ss past an hour", () => {
        expect(formatTime(5)).toBe("0:05")
        expect(formatTime(75.9)).toBe("1:15")
        expect(formatTime(3725)).toBe("1:02:05")
    })
})

describe("youTubeId", () => {
    it("finds the video id in the forms of YouTube URL", () => {
        expect(youTubeId("https://www.youtube.com/watch?v=abcdefghijk")).toBe(
            "abcdefghijk",
        )
        expect(
            youTubeId("https://youtube.com/watch?feature=x&v=abcdefghijk"),
        ).toBe("abcdefghijk")
        expect(youTubeId("https://youtu.be/abcdefghijk")).toBe("abcdefghijk")
        expect(youTubeId("https://example.org/a.mp3")).toBeNull()
        expect(youTubeId(undefined)).toBeNull()
    })
})

describe("excerpt", () => {
    const text = "a b c d e f moddey g h i j k"
    const moddey = { start: 12, end: 18 }

    it("cuts a long line to the match and its context, moving the highlight", () => {
        const cut = excerpt(text, [moddey], 2)
        expect(cut.text).toBe("… e f moddey g h …")
        const h = cut.highlights?.[0] ?? { start: 0, end: 0 }
        expect(cut.text.slice(h.start, h.end)).toBe("moddey")
    })

    it("centres on the first match, dropping later ones outside the cut", () => {
        const long = "x x x moddey x x x x x x x x x x moddey"
        const cut = excerpt(
            long,
            [
                { start: 6, end: 12 },
                { start: 33, end: 39 },
            ],
            2,
        )
        expect(cut.text).toBe("… x x moddey x x …")
        expect(cut.highlights).toHaveLength(1)
    })

    it("keeps a line short enough already, or one without matches", () => {
        expect(excerpt(text, [moddey], 20).text).toBe(text)
        expect(excerpt(text, undefined, 2).text).toBe(text)
    })
})

describe("machine English", () => {
    const machine: SpeechHit = {
        ...hit,
        english: undefined,
        machineEnglish: "there was a big dog at him",
        machineEnglishHighlights: [{ start: 16, end: 19 }],
        manxHighlights: undefined,
    }
    const line = (h: SpeechHit, showEnglish = true) =>
        render(<SpeechLine hit={h} seekable={true} showEnglish={showEnglish} />)
            .container

    it("is highlighted, and named in the transcription's box, in its colour (D175)", () => {
        const container = line(machine)
        const english = container.querySelector(".speech-english")
        expect(english?.textContent).toContain("there was a big dog at him")
        expect(english?.querySelector("mark")?.textContent).toBe("dog")
        const boxes = container.querySelectorAll(".speech-badge")
        expect(boxes).toHaveLength(1)
        expect(
            [...boxes[0].children].map((label) => label.textContent),
        ).toEqual(["AI transcription", "AI translation"])
        expect(boxes[0].className).toContain("band-amber")
        expect(boxes[0].getAttribute("data-confidence")).toBe("72% confidence")
    })

    it("has a grey pill of its own where a person transcribed the line", () => {
        const container = line({
            ...machine,
            origin: "human",
            confidence: undefined,
        })
        const pills = [...container.querySelectorAll(".speech-badge")]
        expect(pills.map((p) => p.textContent)).toEqual([
            "Human",
            "AI translation",
        ])
        expect(pills[1].className).not.toContain("band-")
    })

    it("is shaded only where the Manx line is doubtful (D168)", () => {
        expect(line(machine).querySelector(".speech-doubtful")).toBeNull()
        cleanup()
        const doubtful = line({ ...machine, confidence: 59 })
        expect(
            doubtful.querySelector(".speech-doubtful")?.textContent,
        ).toContain("there was a big dog")
    })

    it("is not shown with human English, or where English is not shown", () => {
        expect(line(hit).textContent).not.toContain("AI translation")
        cleanup()
        expect(line(machine, false).textContent).not.toContain("big dog")
    })
})
