import "./Contributions.css"

import { Suspense, use, useEffect, useMemo } from "react"
import { CircularProgress } from "@mui/material"
import { Link } from "react-router-dom"
import { Corpus, NewDocList } from "../components/NewDocList"

type Contributor = { name: string; documentCount: number }

const fetchContributors = async (corpus: Corpus): Promise<Contributor[]> => {
    const url =
        corpus == "speech" ? "/api/Speech/Contributions" : "/api/contributions"
    const res = await fetch(url)
    if (!res.ok) {
        throw new Error(`fetch ${url} returned: ${res.status}`)
    }
    return (await res.json()) as Contributor[]
}

const ContributorList = (props: {
    promise: Promise<Contributor[] | "error">
    /** what is counted: "text" */
    unit: string
}) => {
    const contributors = use(props.promise)
    if (contributors == "error") {
        return <div>Something went wrong, please try again.</div>
    }
    if (!contributors.length) {
        return <div>No contributors are credited in the metadata yet.</div>
    }
    return (
        <ol className="contributor-list">
            {contributors.map((contributor) => (
                <li key={contributor.name} className="contributor-row">
                    <div className="contributor-head">
                        <span className="contributor-name">
                            {contributor.name}
                        </span>
                        <span className="contributor-count">
                            {contributor.documentCount.toLocaleString()}{" "}
                            {props.unit}
                            {contributor.documentCount == 1 ? "" : "s"}
                        </span>
                    </div>
                </li>
            ))}
        </ol>
    )
}

/** Who the corpus comes from, and what is new in it: of texts, or of recordings (D182) */
export const Contributions = (props: { corpus?: Corpus }) => {
    const corpus = props.corpus ?? "text"
    const speech = corpus == "speech"
    useEffect(() => {
        document.title = "Contributions | Manx Corpus Search"
        return () => {
            document.title = "Manx Corpus Search"
        }
    }, [])

    const contributorsPromise = useMemo(
        () => fetchContributors(corpus).catch(() => "error" as const),
        [corpus],
    )

    return (
        <div className="contributions-page">
            <h1 className="page-title">Contributions</h1>
            <p className="contributions-intro">
                {speech ? (
                    <>
                        The speech corpus links to recordings that others have
                        made and published.{" "}
                        <Link to="/contribute">
                            Tell us about a recording we're missing.
                        </Link>
                    </>
                ) : (
                    <>
                        The corpus grows through volunteers translating,
                        transcribing and proofreading texts.{" "}
                        <a
                            href="https://github.com/david-allison/manx-search-data/blob/master/CONTRIBUTING.md"
                            target="_blank"
                            rel="noreferrer"
                        >
                            Learn how to get involved.
                        </a>
                    </>
                )}
            </p>
            <div className="contributions-board">
                <div className="section-label">
                    {speech
                        ? "Where the recordings come from"
                        : "All-time contributors"}
                </div>
                <Suspense
                    fallback={
                        <div className="contributions-loading">
                            <CircularProgress />
                        </div>
                    }
                >
                    <ContributorList
                        promise={contributorsPromise}
                        unit={speech ? "recording" : "text"}
                    />
                </Suspense>
            </div>
            <Suspense fallback={null}>
                <NewDocList corpus={corpus} />
            </Suspense>
        </div>
    )
}
