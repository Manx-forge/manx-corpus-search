import { afterEach, describe, expect, it, vi } from "vitest"
import { cleanup, render, screen } from "@testing-library/react"
import { MemoryRouter } from "react-router-dom"
import { act } from "react"
import { Contributions } from "./Contributions"
import { NewDocList } from "../components/NewDocList"

afterEach(() => {
    cleanup()
    vi.unstubAllGlobals()
})

const answers: Record<string, unknown> = {
    "/api/Speech/Contributions": [
        { name: "Learn Manx", documentCount: 4340 },
        { name: "Wikitongues", documentCount: 1 },
    ],
    "/api/Speech/Latest": [
        {
            name: "Abbyr Shen Reesht",
            ident: "speech-09376",
            uploaded: "2027-01-01T03:10:00",
            collection: null,
            count: 1,
        },
        {
            name: "Learn Manx: Cowag",
            ident: "speech-08123",
            uploaded: "2026-10-05T04:50:38",
            collection: "learn_manx/cowag",
            count: 106,
        },
    ],
    "/api/contributions": [{ name: "Rob Teare", documentCount: 2 }],
    "/api/metadata/latest": [
        {
            name: "Slattysyn 1938",
            ident: "Acts-1938",
            uploaded: "2026-11-02T15:42:32",
        },
    ],
}

const show = async (page: React.ReactNode) => {
    vi.stubGlobal(
        "fetch",
        vi.fn((url: string) =>
            Promise.resolve(new Response(JSON.stringify(answers[url]))),
        ),
    )
    await act(async () => {
        render(<MemoryRouter>{page}</MemoryRouter>)
        await Promise.resolve()
    })
}

describe("Contributions (D182)", () => {
    it("lists the speech corpus's sources and newest recordings", async () => {
        await show(<Contributions corpus="speech" />)
        await screen.findByText("4,340 recordings")
        screen.getByText("1 recording")
        const link = await screen.findByText("Abbyr Shen Reesht")
        expect(link.getAttribute("href")).toBe("/speech/speech-09376")
        screen.getByText("January 2027")
        expect(
            screen
                .getByText("Learn Manx: Cowag · 106 recordings")
                .getAttribute("href"),
        ).toBe("/Browse?corpus=speech&collection=learn_manx%2Fcowag")
    })

    it("is still the texts' own page by default", async () => {
        await show(<Contributions />)
        await screen.findByText("2 texts")
        const link = await screen.findByText("Slattysyn 1938")
        expect(link.getAttribute("href")).toBe("/docs/Acts-1938")
    })

    it("is linked from the speech home page's list", async () => {
        await show(<NewDocList corpus="speech" contributionsLink />)
        const link = await screen.findByText("All contributions →")
        expect(link.getAttribute("href")).toBe("/speech/contributions")
    })
})
